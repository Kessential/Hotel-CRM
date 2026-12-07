namespace HotelCRM.Domain.Hotel;

/// <summary>
/// One line of the services a guest used in a stay, as the stay detail of frm203 lists it: the usage joined with
/// the name and group of its service, read in one JOIN query.
/// </summary>
/// <param name="Id">Id of the usage.</param>
/// <param name="ServiceId">Id of the hotel service used.</param>
/// <param name="ServiceName">Name of the service.</param>
/// <param name="Category">Group the service is listed under.</param>
/// <param name="Quantity">Units used.</param>
/// <param name="UnitPrice">Price of one unit in VND when it was used.</param>
/// <param name="UsedAt">When the use was recorded.</param>
public sealed record ServiceUsageRow(
    int Id,
    int ServiceId,
    string ServiceName,
    string Category,
    int Quantity,
    decimal UnitPrice,
    DateTime UsedAt)
{
    /// <summary>Amount of this line in VND: units times the price at the time.</summary>
    public decimal Total => Quantity * UnitPrice;
}
