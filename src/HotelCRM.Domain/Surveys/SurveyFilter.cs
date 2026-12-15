namespace HotelCRM.Domain.Surveys;

/// <summary>
/// The filter bar of frm105 (<c>09-giao-dien.md</c> 3.7). Every value is optional; the page starts with
/// Pending and checks that <see cref="To"/> is not before <see cref="From"/>.
/// </summary>
/// <param name="Status">Pending or Completed, or null for both ("Tất cả").</param>
/// <param name="CustomerName">Part of the customer's name, in any letter case.</param>
/// <param name="From">First check-out date, the whole day included.</param>
/// <param name="To">Last check-out date, the whole day included.</param>
public sealed record SurveyFilter(
    SurveyStatus? Status = null,
    string? CustomerName = null,
    DateTime? From = null,
    DateTime? To = null);
