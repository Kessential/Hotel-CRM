using HotelCRM.Domain.Customers;

namespace HotelCRM.Domain.Campaigns;

/// <summary>
/// One row of the target list of a campaign (frm206 detail, one line of BM7), with the customer's name and phone.
/// The name of the employee who recorded the answer is looked up by the service through <c>IEmployeeDirectory</c>.
/// </summary>
/// <param name="CustomerId">Customer on the list.</param>
/// <param name="CustomerName">Full name of the customer.</param>
/// <param name="Phone">Phone of the customer.</param>
/// <param name="Channel">Channel the offer was sent through.</param>
/// <param name="SentAt">When the offer was sent.</param>
/// <param name="Response">Answer; null while there is none.</param>
/// <param name="RespondedAt">When the answer was recorded; null while there is none.</param>
/// <param name="RecordedById">Employee who recorded the answer; null while there is none.</param>
public sealed record CampaignTargetRow(
    int CustomerId,
    string CustomerName,
    string Phone,
    ContactChannel Channel,
    DateTime SentAt,
    CampaignResponse? Response,
    DateTime? RespondedAt,
    int? RecordedById);
