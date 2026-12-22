using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Loyalty;
using HotelCRM.Domain.Paging;
using HotelCRM.Domain.Staff;

namespace HotelCRM.BLL.Services;

/// <summary>
/// UC09: the reward catalogue (F7.1, frm204) and the point ledger with its redemptions (F7.2, frm205). Every method
/// that writes checks the permission on its first line (Q6), then looks up and writes inside one transaction. The
/// transaction takes the write lock when it starts, so two requests cannot both spend the same points or both take
/// the last unit of a reward.
/// </summary>
public sealed class LoyaltyService
{
    /// <summary>How far ahead the home page looks for birthdays, in days.</summary>
    public const int BirthdayDays = 30;

    private readonly IRewardRepository _rewards;
    private readonly IRewardRedemptionRepository _redemptions;
    private readonly IPointTransactionRepository _points;
    private readonly ICustomerRepository _customers;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IClock _clock;

    /// <summary>Creates the service on the request's repositories and unit of work.</summary>
    public LoyaltyService(
        IRewardRepository rewards,
        IRewardRedemptionRepository redemptions,
        IPointTransactionRepository points,
        ICustomerRepository customers,
        IUnitOfWork unitOfWork,
        IClock clock)
    {
        _rewards = rewards;
        _redemptions = redemptions;
        _points = points;
        _customers = customers;
        _unitOfWork = unitOfWork;
        _clock = clock;
    }

    /// <summary>
    /// frm001, the customer figures; every role may read:
    /// 1. reads the tier and date of birth of every customer in one query;
    /// 2. counts the customers of each tier;
    /// 3. keeps the birthdays of the next <see cref="BirthdayDays"/> days, today included, and reads the phone and
    ///    email of those customers in one query.
    /// </summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public CustomerHomeStats GetHomeStats()
    {
        DateTime today = _clock.Now.Date;
        IReadOnlyList<CustomerSegmentSource> customers = _customers.GetSegmentSources();

        var tiers = new List<TierCount>();
        for (MembershipTier? tier = new StandardTier(); tier is not null; tier = tier.Next())
        {
            tiers.Add(new TierCount(tier.Name, customers.Count(c => c.Tier.Name == tier.Name)));
        }

        Dictionary<int, DateTime> coming = customers
            .Where(c => c.DateOfBirth is not null)
            .Select(c => (c.CustomerId, Date: Customer.NextBirthday(c.DateOfBirth!.Value, today)))
            .Where(c => (c.Date - today).Days <= BirthdayDays)
            .ToDictionary(c => c.CustomerId, c => c.Date);
        List<UpcomingBirthday> birthdays = _customers.FindByIds(coming.Keys.ToList())
            .Select(c => new UpcomingBirthday(
                c.Id, c.FullName, c.Phone, c.Email, coming[c.Id], (coming[c.Id] - today).Days))
            .OrderBy(b => b.Date)
            .ThenBy(b => b.CustomerId)
            .ToList();

        return new CustomerHomeStats(tiers, birthdays);
    }

    /// <summary>frm204 and the "Đổi quà" tab of frm205: every reward, inactive ones too; every role may read.</summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public IReadOnlyList<Reward> GetRewards()
    {
        return _rewards.GetAll();
    }

    /// <summary>
    /// frm205, customer list: one page of the customers whose name, phone, email or identity number contains
    /// <paramref name="keyword"/> (every customer when it is blank); every role may read.
    /// </summary>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public PagedResult<CustomerRow> SearchCustomers(string? keyword, PageRequest page)
    {
        return _customers.SearchPage(new CustomerFilter(keyword), page);
    }

    /// <summary>
    /// frm205, detail page:
    /// 1. finds the customer;
    /// 2. reads the balance, the point ledger and the redemptions.
    /// </summary>
    /// <exception cref="BusinessRuleException">No customer has this Id.</exception>
    /// <exception cref="DataAccessException">The database could not be read.</exception>
    public LoyaltyAccount GetLedger(int customerId)
    {
        Customer customer = FindCustomer(customerId);

        // Capture the revision before the balance: an intervening redemption must stale this form.
        var redemptions = _redemptions.GetByCustomer(customerId);
        return new LoyaltyAccount(
            customer,
            _points.GetBalance(customerId),
            _points.GetLedger(customerId),
            redemptions);
    }

    /// <summary>
    /// F7.1, adds a reward, or edits one when <paramref name="id"/> is given:
    /// 1. <c>actor.EnsureCanManageCatalogs()</c>;
    /// 2. when editing, verifies stock against the original form;
    /// 3. builds it, which checks the fields;
    /// 4. looks up whether another reward uses the name, ignoring letter case, and lets the reward refuse it;
    /// 5. saves it. A new points cost applies to later redemptions only, since a redemption keeps its own (Q10).
    /// </summary>
    /// <returns>The Id of the saved reward.</returns>
    /// <exception cref="AuthorizationException">The actor may not edit the catalogues.</exception>
    /// <exception cref="ValidationException">The name is empty, the cost is not positive or the quantity is negative.</exception>
    /// <exception cref="BusinessRuleException">No reward has this Id, or the name is taken.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public int SaveReward(
        Employee actor, int? id, string name, int pointsCost, MembershipTier minTier, int quantity, bool isActive,
        int? originalQuantity = null)
    {
        actor.EnsureCanManageCatalogs();

        return _unitOfWork.Execute(() =>
        {
            if (id is { } existingId)
            {
                if (FindReward(existingId).Quantity != originalQuantity)
                {
                    throw new BusinessRuleException("Tồn kho đã thay đổi. Tải lại trang rồi sửa quà.");
                }
            }

            // Id 0 for a new reward: no stored one has it, so the name lookup leaves nothing out.
            var reward = new Reward(id ?? 0, name, pointsCost, minTier, quantity, isActive);
            reward.EnsureNameUnique(_rewards.GetAll().Any(other =>
                other.Id != reward.Id && string.Equals(other.Name, reward.Name, StringComparison.OrdinalIgnoreCase)));

            if (id is null)
            {
                return _rewards.Add(reward);
            }

            _rewards.Update(reward);
            return reward.Id;
        });
    }

    /// <summary>
    /// F7.2, redeem a reward (BM6, one transaction):
    /// 1. <c>actor.EnsureCanRedeemRewards()</c>;
    /// 2. finds the customer and the reward, and reads the balance;
    /// 3. lets the reward check its conditions, take one unit from stock and fix the points spent (Q10);
    /// 4. saves the redemption and reads it back with the Id the database gave it;
    /// 5. writes the negative ledger line and saves the reward's stock.
    /// The customer's lifetime points and tier do not change (Q9).
    /// </summary>
    /// <returns>What was handed over and the balance left.</returns>
    /// <exception cref="AuthorizationException">The actor may not redeem rewards.</exception>
    /// <exception cref="BusinessRuleException">No customer or reward has this Id, or Q10 refuses the redemption.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public RedeemResult Redeem(Employee actor, int customerId, int rewardId, int? expectedCount)
    {
        actor.EnsureCanRedeemRewards();

        return _unitOfWork.Execute(() =>
        {
            Customer customer = FindCustomer(customerId);
            // Cancellation keeps its row, so an old form cannot become current again.
            if (_redemptions.GetByCustomer(customerId).Count != expectedCount)
            {
                throw new BusinessRuleException("Lịch sử đổi quà đã thay đổi. Kiểm tra lại trước khi đổi tiếp.");
            }

            Reward reward = FindReward(rewardId);

            // Id 0: the database gives the real one.
            RewardRedemption draft = reward.Redeem(
                0, customer.Id, customer.Tier, _points.GetBalance(customer.Id), actor.Id, _clock.Now);
            RewardRedemption saved = FindRedemption(_redemptions.Add(draft));
            _points.Add(PointTransaction.ForRedemption(0, saved));
            _rewards.Update(reward);

            return new RedeemResult(reward.Name, saved.PointsSpent, _points.GetBalance(customer.Id));
        });
    }

    /// <summary>
    /// F7.2, cancel a redemption (one transaction):
    /// 1. <c>actor.EnsureCanRedeemRewards()</c>;
    /// 2. finds the redemption and its reward;
    /// 3. lets the reward cancel it, which refuses a second time, and put the unit back (Q10);
    /// 4. saves both and writes the refund line. The old negative line stays: the ledger is only added to.
    /// </summary>
    /// <exception cref="AuthorizationException">The actor may not redeem rewards.</exception>
    /// <exception cref="BusinessRuleException">No redemption has this Id, or it is already cancelled.</exception>
    /// <exception cref="DataAccessException">The database could not be read or written.</exception>
    public void CancelRedemption(Employee actor, int redemptionId)
    {
        actor.EnsureCanRedeemRewards();

        _unitOfWork.Execute(() =>
        {
            RewardRedemption redemption = FindRedemption(redemptionId);
            Reward reward = FindReward(redemption.RewardId);
            reward.CancelRedemption(redemption);
            _redemptions.Update(redemption);
            _rewards.Update(reward);
            _points.Add(PointTransaction.ForRefund(0, redemption, _clock.Now));
        });
    }

    private Customer FindCustomer(int customerId)
    {
        return _customers.FindById(customerId)
            ?? throw new BusinessRuleException($"Không tìm thấy khách hàng {customerId}.");
    }

    private Reward FindReward(int rewardId)
    {
        return _rewards.FindById(rewardId)
            ?? throw new BusinessRuleException($"Không tìm thấy quà {rewardId}.");
    }

    private RewardRedemption FindRedemption(int redemptionId)
    {
        return _redemptions.FindById(redemptionId)
            ?? throw new BusinessRuleException($"Không tìm thấy lượt đổi quà {redemptionId}.");
    }
}
