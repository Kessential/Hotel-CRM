namespace HotelCRM.BLL.Services;

/// <summary>A previewed customer who was not added when the campaign was saved.</summary>
/// <param name="CustomerId">The customer.</param>
/// <param name="FullName">Full name, for the message.</param>
/// <param name="Reason">Why they were left out.</param>
public sealed record ExcludedCustomer(int CustomerId, string FullName, CampaignExclusion Reason);
