using HotelCRM.BLL.Services;
using HotelCRM.Domain.Staff;
using HotelCRM.GUI.Ui;

namespace HotelCRM.GUI.Customers;

/// <summary>Both booking screens use the same actions and success messages.</summary>
internal static class StayActions
{
    internal static string CheckIn(StayService stays, Employee actor, int bookingId)
    {
        stays.CheckIn(actor, bookingId);
        return $"Đã nhận phòng cho đặt phòng {bookingId}.";
    }

    internal static string CheckOut(StayService stays, Employee actor, int bookingId)
    {
        CheckOutResult result = stays.CheckOut(actor, bookingId);
        string upgrade = result.Upgraded ? $" Khách lên hạng {result.TierName}." : "";
        return $"Đã trả phòng, cộng {Fmt.Number(result.Points)} điểm.{upgrade}";
    }
}
