using HotelCRM.Domain.Common;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Hotel;
using HotelCRM.Domain.Loyalty;
using HotelCRM.GUI.Ui;

namespace HotelCRM.GUI.Demo;

/// <summary>
/// TEMPORARY repositories of TV2's tables over <see cref="SampleHotelData"/>, replaced by the SQLite
/// repositories. One class implements every interface only because it is throw-away code; the
/// SQLite version has one repository per table.
/// </summary>
public sealed class SampleRepositories :
    IBookingRepository, IRoomRepository, ICustomerRepository, IPointLedgerRepository, IRewardRepository, IRedemptionRepository
{
    private readonly SampleHotelData _data;
    private int _nextLedgerId = 1000;

    /// <summary>Writes into the shared sample store.</summary>
    public SampleRepositories(SampleHotelData data)
    {
        _data = data;
    }

    /// <inheritdoc />
    Booking IBookingRepository.GetRequired(int bookingId)
    {
        lock (_data.Sync)
        {
            return _data.Bookings.FirstOrDefault(b => b.Id == bookingId)
                ?? throw new BusinessRuleException($"Không tìm thấy đặt phòng {Fmt.BookingCode(bookingId)}.");
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<Booking> GetBlockingBookings(int roomId)
    {
        lock (_data.Sync)
        {
            return _data.Bookings.Where(b => b.RoomId == roomId && b.BlocksRoom).ToList();
        }
    }

    /// <inheritdoc />
    int IBookingRepository.NextId()
    {
        lock (_data.Sync)
        {
            return _data.Bookings.Max(b => b.Id) + 1;
        }
    }

    /// <inheritdoc />
    public void Save(Booking booking)
    {
        lock (_data.Sync)
        {
            if (!_data.Bookings.Contains(booking))
            {
                _data.Bookings.Add(booking);
            }
        }
    }

    /// <inheritdoc />
    Room IRoomRepository.GetRequired(int roomId)
    {
        lock (_data.Sync)
        {
            return _data.Rooms.FirstOrDefault(r => r.Id == roomId)
                ?? throw new BusinessRuleException($"Không tìm thấy phòng có mã {roomId}.");
        }
    }

    /// <inheritdoc />
    public RoomType GetRequiredType(int roomTypeId)
    {
        lock (_data.Sync)
        {
            return _data.Rooms.Select(r => r.RoomType).FirstOrDefault(t => t.Id == roomTypeId)
                ?? throw new BusinessRuleException($"Không tìm thấy loại phòng có mã {roomTypeId}.");
        }
    }

    /// <inheritdoc />
    public void SaveType(RoomType roomType)
    {
        // Same object as the rooms hold: the changed picture is already there.
    }

    /// <inheritdoc />
    Customer ICustomerRepository.GetRequired(int customerId)
    {
        lock (_data.Sync)
        {
            return _data.Customers.FirstOrDefault(c => c.Id == customerId)
                ?? throw new BusinessRuleException($"Không tìm thấy khách {Fmt.CustomerCode(customerId)}.");
        }
    }

    /// <inheritdoc />
    public void Save(Customer customer)
    {
        // The store keeps the same object, so the changed tier and points are already there.
    }

    /// <inheritdoc />
    public int GetBalance(int customerId)
    {
        lock (_data.Sync)
        {
            return _data.Ledger.Where(l => l.CustomerId == customerId).Sum(l => l.Points);
        }
    }

    /// <inheritdoc />
    int IPointLedgerRepository.NextId()
    {
        return Interlocked.Increment(ref _nextLedgerId);
    }

    /// <inheritdoc />
    public void Add(PointTransaction transaction)
    {
        string reference = transaction.BookingId is int bookingId ? Fmt.BookingCode(bookingId)
            : transaction.RedemptionId is int redemptionId ? Fmt.RedemptionCode(redemptionId)
            : $"#{transaction.Id}";
        lock (_data.Sync)
        {
            _data.Ledger.Add((transaction.CustomerId, transaction.CreatedAt, transaction.Reason, transaction.Points, reference));
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<Reward> GetAll()
    {
        lock (_data.Sync)
        {
            return _data.Rewards.OrderBy(r => r.PointsCost).ToList();
        }
    }

    /// <inheritdoc />
    Reward IRewardRepository.GetRequired(int rewardId)
    {
        lock (_data.Sync)
        {
            return _data.Rewards.FirstOrDefault(r => r.Id == rewardId)
                ?? throw new BusinessRuleException($"Không tìm thấy quà có mã {rewardId}.");
        }
    }

    /// <inheritdoc />
    int IRewardRepository.NextId()
    {
        lock (_data.Sync)
        {
            return _data.Rewards.Max(r => r.Id) + 1;
        }
    }

    /// <inheritdoc />
    public void Save(Reward reward)
    {
        lock (_data.Sync)
        {
            if (!_data.Rewards.Contains(reward))
            {
                _data.Rewards.Add(reward);
            }
        }
    }

    /// <inheritdoc />
    RewardRedemption IRedemptionRepository.GetRequired(int redemptionId)
    {
        lock (_data.Sync)
        {
            return _data.Redemptions.FirstOrDefault(r => r.Id == redemptionId)
                ?? throw new BusinessRuleException($"Không tìm thấy lượt đổi quà {Fmt.RedemptionCode(redemptionId)}.");
        }
    }

    /// <inheritdoc />
    public IReadOnlyList<RewardRedemption> GetByCustomer(int customerId)
    {
        lock (_data.Sync)
        {
            return _data.Redemptions.Where(r => r.CustomerId == customerId).OrderByDescending(r => r.RedeemedAt).ToList();
        }
    }

    /// <inheritdoc />
    int IRedemptionRepository.NextId()
    {
        lock (_data.Sync)
        {
            return _data.Redemptions.Count == 0 ? 1 : _data.Redemptions.Max(r => r.Id) + 1;
        }
    }

    /// <inheritdoc />
    public void Save(RewardRedemption redemption)
    {
        lock (_data.Sync)
        {
            if (!_data.Redemptions.Contains(redemption))
            {
                _data.Redemptions.Add(redemption);
            }
        }
    }
}
