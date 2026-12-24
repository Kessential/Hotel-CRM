using HotelCRM.BLL.Segments;
using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC10, F8.1: care campaigns and the answers of their customers (frm206). The Context of the Strategy pattern: it
/// knows only <see cref="ISegmentStrategy"/>, and the strategy is picked by its code at run time, so a new segment
/// needs no change here.
/// </summary>
public sealed class CampaignService
{
    private readonly IReadOnlyList<ISegmentStrategy> _segments;
    private readonly ICampaignRepository _campaigns;
    private readonly ICustomerRepository _customers;
    private readonly ITicketQuery _tickets;
    private readonly IEmployeeDirectory _employees;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>Creates the service on the registered segments and the request's repositories.</summary>
    /// <param name="segments">Every segment strategy, in the order the form lists them.</param>
    /// <param name="tickets">Open complaints, answered by the ticket subsystem (L4).</param>
    /// <param name="employees">Employee names, answered by the ticket subsystem.</param>
    public CampaignService(
        IReadOnlyList<ISegmentStrategy> segments,
        ICampaignRepository campaigns,
        ICustomerRepository customers,
        ITicketQuery tickets,
        IEmployeeDirectory employees,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _segments = segments;
        _campaigns = campaigns;
        _customers = customers;
        _tickets = tickets;
        _employees = employees;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>The segments the campaign form offers.</summary>
    public IReadOnlyList<ISegmentStrategy> GetSegments()
    {
        return _segments;
    }

    /// <summary>frm206, campaign list; every role may read.</summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<CampaignRow> GetAll()
    {
        return _campaigns.GetAll();
    }

    /// <summary>
    /// frm206, detail page:
    /// 1. finds the campaign;
    /// 2. reads its target list;
    /// 3. asks for the names of the employees who recorded answers, once for the whole list.
    /// </summary>
    /// <exception cref="BusinessRuleException">No campaign has this Id.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public CampaignDetail GetDetail(int campaignId)
    {
        Campaign campaign = FindCampaign(campaignId);
        IReadOnlyList<CampaignTargetRow> targets = _campaigns.GetTargets(campaignId);

        List<int> employeeIds = targets.Select(t => t.RecordedById).OfType<int>().Distinct().ToList();
        IReadOnlyDictionary<int, string> names = _employees.GetNames(employeeIds);

        return new CampaignDetail(
            campaign,
            targets
                .Select(t => new CampaignTargetDetail(
                    t, t.RecordedById is { } id ? names.GetValueOrDefault(id) : null))
                .ToList());
    }

    /// <summary>
    /// UC10 steps A2 and A3, who would receive the offer:
    /// 1. <c>actor.EnsureCanCreateCampaigns()</c>;
    /// 2. reads every customer in one query and keeps those the chosen strategy includes on the start date;
    /// 3. leaves out those without marketing consent;
    /// 4. asks the ticket subsystem once about the others and leaves out those with an open complaint (L4).
    /// Nothing is written.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not create campaigns.</exception>
    /// <exception cref="BusinessRuleException">No segment has this code.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public CampaignPreview PreviewTargets(Employee actor, string segmentCode, DateTime startDate)
    {
        actor.EnsureCanCreateCampaigns();

        List<CustomerSegmentSource> members = FindMembers(FindSegment(segmentCode), startDate);
        List<CustomerSegmentSource> consenting = members.Where(m => m.MarketingConsent).ToList();
        IReadOnlySet<int> complaining = FindComplaining(consenting);

        return new CampaignPreview(
            consenting.Where(m => Campaign.IsEligible(m.MarketingConsent, complaining.Contains(m.CustomerId))).ToList(),
            members.Count - consenting.Count,
            complaining.Count);
    }

    /// <summary>
    /// UC10 step A4, saves a campaign for the previewed customers (one transaction):
    /// 1. <c>actor.EnsureCanCreateCampaigns()</c>;
    /// 2. builds the campaign, which checks the fields (Q11), and finds its segment;
    /// 3. reads the customers again and asks about open complaints once (L4);
    /// 4. adds every previewed customer who is still in the segment and still eligible; the others are left out
    ///    and returned with the reason (flow A4a);
    /// 5. lets the campaign refuse an empty list (Q11) and saves it with its targets.
    /// </summary>
    /// <param name="draft">The fields of the form.</param>
    /// <param name="customerIds">The customers the preview showed.</param>
    /// <exception cref="AuthorizationException">The actor may not create campaigns.</exception>
    /// <exception cref="ValidationException">A field is missing or the end date is before the start date.</exception>
    /// <exception cref="BusinessRuleException">
    /// No segment has this code, an Id is no customer, the campaign is already over, or nobody is left to receive it.
    /// </exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public CampaignCreated Create(Employee actor, CampaignDraft draft, IReadOnlyCollection<int> customerIds)
    {
        actor.EnsureCanCreateCampaigns();

        return _unitOfWork.Execute(() =>
        {
            DateTime now = _clock.Now;
            // Id 0: the database gives the real one.
            var campaign = new Campaign(
                0, draft.Name, draft.SegmentCode, draft.Offer, draft.StartDate, draft.EndDate, actor.Id, now);
            ISegmentStrategy segment = FindSegment(campaign.SegmentCode);

            Dictionary<int, CustomerSegmentSource> customers =
                _customers.GetSegmentSources().ToDictionary(c => c.CustomerId);
            List<CustomerSegmentSource> chosen = customerIds.Distinct()
                .Select(id => customers.GetValueOrDefault(id)
                    ?? throw new BusinessRuleException($"Không tìm thấy khách hàng {id}."))
                .ToList();
            IReadOnlySet<int> complaining = FindComplaining(chosen);

            var excluded = new List<ExcludedCustomer>();
            foreach (CustomerSegmentSource customer in chosen)
            {
                bool hasComplaint = complaining.Contains(customer.CustomerId);
                CampaignExclusion? reason = FindExclusion(customer, segment, campaign.StartDate, hasComplaint);
                if (reason is { } why)
                {
                    excluded.Add(new ExcludedCustomer(customer.CustomerId, customer.FullName, why));
                }
                else
                {
                    campaign.AddTarget(
                        customer.CustomerId, customer.MarketingConsent, hasComplaint, draft.Channel, now);
                }
            }

            campaign.EnsureHasTargets();
            return new CampaignCreated(_campaigns.Add(campaign), campaign.Targets.Count, excluded);
        });
    }

    /// <summary>
    /// UC10 flow B, records or replaces the answer of one customer:
    /// 1. no permission to check: every logged-in employee may record answers (Q6);
    /// 2. finds the campaign;
    /// 3. lets it record the answer with the actor and the time of the clock (Q11);
    /// 4. saves that target.
    /// </summary>
    /// <exception cref="BusinessRuleException">
    /// No campaign has this Id, it is over, or the customer is not on its list.
    /// </exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void RecordResponse(Employee actor, int campaignId, int customerId, CampaignResponse response)
    {
        _unitOfWork.Execute(() =>
        {
            Campaign campaign = FindCampaign(campaignId);
            campaign.RecordResponse(customerId, response, actor.Id, _clock.Now);
            _campaigns.SaveResponse(campaignId, campaign.Targets.Single(t => t.CustomerId == customerId));
        });
    }

    private static CampaignExclusion? FindExclusion(
        CustomerSegmentSource customer, ISegmentStrategy segment, DateTime startDate, bool hasComplaint)
    {
        if (!segment.Includes(ToCandidate(customer), startDate))
        {
            return CampaignExclusion.NotInSegment;
        }

        if (Campaign.IsEligible(customer.MarketingConsent, hasComplaint))
        {
            return null;
        }

        return customer.MarketingConsent ? CampaignExclusion.OpenComplaint : CampaignExclusion.NoConsent;
    }

    private List<CustomerSegmentSource> FindMembers(ISegmentStrategy segment, DateTime startDate)
    {
        return _customers.GetSegmentSources()
            .Where(customer => segment.Includes(ToCandidate(customer), startDate))
            .ToList();
    }

    private IReadOnlySet<int> FindComplaining(IEnumerable<CustomerSegmentSource> customers)
    {
        return _tickets.GetCustomersWithOpenComplaints(customers.Select(c => c.CustomerId).ToList());
    }

    private ISegmentStrategy FindSegment(string segmentCode)
    {
        return _segments.FirstOrDefault(s => s.Code == segmentCode)
            ?? throw new BusinessRuleException($"Không tìm thấy phân khúc {segmentCode}.");
    }

    private Campaign FindCampaign(int campaignId)
    {
        return _campaigns.FindById(campaignId)
            ?? throw new BusinessRuleException($"Không tìm thấy chương trình chăm sóc {campaignId}.");
    }

    private static SegmentCandidate ToCandidate(CustomerSegmentSource customer)
    {
        return new SegmentCandidate(
            customer.CustomerId, customer.Tier, customer.DateOfBirth, customer.StayCheckOutDates);
    }
}
