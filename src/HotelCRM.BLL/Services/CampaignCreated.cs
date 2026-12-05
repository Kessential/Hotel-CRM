namespace HotelCRM.BLL.Services;

/// <summary>Outcome of <see cref="CampaignService.Create"/>, for the message on frm206.</summary>
/// <param name="Id">Id of the saved campaign.</param>
/// <param name="TargetCount">Customers on its list.</param>
/// <param name="Excluded">Previewed customers who were left out when saving (UC10 flow A4a).</param>
public sealed record CampaignCreated(int Id, int TargetCount, IReadOnlyList<ExcludedCustomer> Excluded);
