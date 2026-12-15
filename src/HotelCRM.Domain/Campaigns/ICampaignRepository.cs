namespace HotelCRM.Domain.Campaigns;

/// <summary>
/// Reads and writes care campaigns in <c>campaigns</c> and their target lists in <c>campaign_targets</c>.
/// Implemented by the DAL (<c>CampaignRepository</c>). The target list is part of the campaign (composition), so
/// a campaign is saved and loaded with it.
/// </summary>
public interface ICampaignRepository
{
    /// <summary>Every campaign with its target and answer counts, latest start first, in one grouped query.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<CampaignRow> GetAll();

    /// <summary>
    /// R4: every campaign whose start date is between <paramref name="from"/> and <paramref name="to"/> (days, both
    /// included; null means no bound), latest start first, with its counts by answer, in one grouped query.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<CampaignReportRow> GetReport(DateTime? from, DateTime? to);

    /// <summary>The campaign with the given Id and its whole target list as stored, or null when there is none.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    Campaign? FindById(int id);

    /// <summary>The target list of one campaign with each customer's name and phone, in one JOIN, ordered by name.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    IReadOnlyList<CampaignTargetRow> GetTargets(int campaignId);

    /// <summary>
    /// Saves a new campaign and every target in <see cref="Campaign.Targets"/>, all or nothing, and returns the Id
    /// SQLite gave the campaign; <see cref="Campaign.Id"/> is ignored. The service checks
    /// <see cref="Campaign.EnsureHasTargets"/> first (Q11).
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">A row could not be written.</exception>
    int Add(Campaign campaign);

    /// <summary>
    /// Writes the answer of one target after <see cref="Campaign.RecordResponse"/>: answer, time and employee.
    /// The channel and the sending time never change.
    /// </summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The row could not be written.</exception>
    void SaveResponse(int campaignId, CampaignTarget target);

    /// <summary>Q13 lookup: whether the customer is on the list of at least one campaign, answered or not.</summary>
    /// <exception cref="HotelCRM.Domain.Common.DataAccessException">The database could not be read.</exception>
    bool IsTargetOfAny(int customerId);
}
