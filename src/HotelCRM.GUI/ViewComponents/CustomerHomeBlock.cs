namespace HotelCRM.GUI.ViewComponents;

/// <summary>The blocks of the customer subsystem on the home page (09-giao-dien.md 2.2).</summary>
public enum CustomerHomeBlock
{
    /// <summary>Figure "Khách đang lưu trú".</summary>
    StayTile,

    /// <summary>Today's arrivals and the guests in house; only for those who handle stays.</summary>
    StayWork,

    /// <summary>"Sinh nhật 30 ngày tới".</summary>
    Birthdays,

    /// <summary>Chart "Khách theo hạng thành viên".</summary>
    TierChart,
}
