using System.Globalization;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.Domain.Surveys;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F4.1 / UC05 / BM3: the satisfaction surveys (Master) and the score of each criterion (Detail),
/// <c>09-giao-dien.md</c> 3.7. Without <c>id</c> the page is the list; with <c>?id=</c> it is one survey, scored
/// here when Pending and read only when Completed. Every role may record a survey (Q6 does not restrict it).
/// </summary>
public sealed class frm105_nv_surveyModel : PageModel
{
    /// <summary>Value of the status filter for Pending surveys (the default).</summary>
    public const string PendingStatus = "pending";

    /// <summary>Value of the status filter for Completed surveys.</summary>
    public const string CompletedStatus = "completed";

    /// <summary>Value of the status filter for both kinds ("Tất cả").</summary>
    public const string AllStatus = "all";

    // "Đã khảo sát" and "Tất cả" read surveys of every date, a number that only grows; without dates the list
    // shows the last 30 days of check-out (07-thiet-ke-lop.md 6.1). Same span as the satisfaction tile of frm001.
    private const int DefaultDays = 30;

    private static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

    private readonly SurveyService _surveys;
    private readonly IClock _clock;

    /// <summary>Creates the page with the request's SurveyService and the clock of the default dates.</summary>
    public frm105_nv_surveyModel(SurveyService surveys, IClock clock)
    {
        _surveys = surveys;
        _clock = clock;
    }

    /// <summary>Status filter: <see cref="PendingStatus"/>, <see cref="CompletedStatus"/> or <see cref="AllStatus"/>.</summary>
    [BindProperty(SupportsGet = true, Name = "status")]
    public string? Status { get; set; }

    /// <summary>Part of the customer's name.</summary>
    [BindProperty(SupportsGet = true, Name = "q")]
    public string? CustomerName { get; set; }

    /// <summary>First check-out date, included.</summary>
    [BindProperty(SupportsGet = true, Name = "from")]
    public DateTime? From { get; set; }

    /// <summary>Last check-out date, included.</summary>
    [BindProperty(SupportsGet = true, Name = "to")]
    public DateTime? To { get; set; }

    /// <summary>The status filter as shown: an unknown value reads as Pending.</summary>
    public string StatusChoice => Status is CompletedStatus or AllStatus ? Status : PendingStatus;

    /// <summary>Rows of the list; null on the detail page or when the dates are wrong.</summary>
    public IReadOnlyList<SurveyRow>? Rows { get; private set; }

    /// <summary>The survey on screen; null on the list page.</summary>
    public SurveyDetail? Detail { get; private set; }

    /// <summary>Scores and comment of the form of a Pending survey.</summary>
    [BindProperty]
    public SurveyInput Input { get; set; } = new();

    /// <summary>Badge of a survey status: Chờ (amber) or Đã khảo sát (green).</summary>
    public static StatusBadge StatusBadge(SurveyStatus status)
    {
        return status == SurveyStatus.Pending
            ? new StatusBadge("Chờ", Tone.Warning)
            : new StatusBadge("Đã khảo sát", Tone.Success);
    }

    /// <summary>Average score with one decimal, "4,2"; "—" when there is none.</summary>
    public static string Average(decimal? score)
    {
        return score is { } value ? value.ToString("0.0", Vietnamese) : "—";
    }

    /// <summary>Key of the field of a criterion in ModelState and in the form: <c>Input.Scores[3]</c>.</summary>
    public static string ScoreKey(int criterionId)
    {
        return $"{nameof(Input)}.{nameof(SurveyInput.Scores)}[{criterionId.ToString(CultureInfo.InvariantCulture)}]";
    }

    /// <summary>
    /// The list, or the survey of <paramref name="id"/>. A refusal on a survey (unknown number) goes back to the
    /// list with the toast; on the list, to the home page.
    /// </summary>
    public IActionResult OnGet(int? id)
    {
        if (id is { } surveyId)
        {
            return ErrorHandler.Run(this, () => ShowDetail(surveyId), () => RedirectToPage("/frm105_nv_survey"));
        }

        return ErrorHandler.Run(this, ShowList, () => RedirectToPage("/frm001_main"));
    }

    /// <summary>
    /// "Lưu khảo sát" → <see cref="SurveyService.Complete"/>. The page first checks that every criterion on the
    /// form has one score and says it next to each one left out; the Domain checks again (Q5).
    /// </summary>
    public IActionResult OnPostComplete(int id)
    {
        return ErrorHandler.Run(this, () =>
        {
            Employee actor = HttpContext.GetActor();
            SurveyDetail detail = _surveys.GetDetail(actor, id);
            foreach (SurveyCriterion criterion in detail.Criteria)
            {
                if (Input.Scores.GetValueOrDefault(criterion.Id) is null)
                {
                    ModelState.AddModelError(ScoreKey(criterion.Id), $"Chọn điểm cho tiêu chí \"{criterion.Name}\".");
                }
            }

            if (!ModelState.IsValid)
            {
                Detail = detail;
                return Page();
            }

            List<SurveyAnswer> answers = Input.Scores
                .Where(pair => pair.Value is not null)
                .Select(pair => new SurveyAnswer(pair.Key, pair.Value!.Value))
                .ToList();
            _surveys.Complete(actor, id, answers, Input.Comment ?? "");
            decimal? average = _surveys.GetDetail(actor, id).Survey.AverageScore;
            TempData[ToastKeys.Success] = $"Đã ghi phiếu khảo sát {id}, điểm trung bình {Average(average)}.";
            return RedirectToPage("/frm105_nv_survey");
        }, () => ShowDetailAfterRefusal(id));
    }

    // After a refused POST the form is drawn again with the toast. If the survey itself cannot be read (unknown
    // number, database down), drawing it would throw again past ErrorHandler, so go back to the list instead
    // (review of PR #85, as frm104 does).
    private IActionResult ShowDetailAfterRefusal(int id)
    {
        return ErrorHandler.Run(this, () => ShowDetail(id), () => RedirectToPage("/frm105_nv_survey"));
    }

    private IActionResult ShowDetail(int id)
    {
        Detail = _surveys.GetDetail(HttpContext.GetActor(), id);
        return Page();
    }

    private IActionResult ShowList()
    {
        if (StatusChoice != PendingStatus && From is null && To is null)
        {
            To = _clock.Now.Date;
            From = To.Value.AddDays(-DefaultDays);
        }

        if (From is not null && To is not null && To < From)
        {
            ModelState.AddModelError(nameof(To), "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.");
            return Page();
        }

        SurveyStatus? status = StatusChoice switch
        {
            CompletedStatus => SurveyStatus.Completed,
            AllStatus => null,
            _ => SurveyStatus.Pending,
        };
        // The survey waiting longest first: it is the one most likely to be forgotten (a completed one has no wait).
        Rows = _surveys.GetPending(HttpContext.GetActor(), new SurveyFilter(status, CustomerName, From, To))
            .OrderByDescending(row => row.WaitingDays ?? -1)
            .ToList();
        return Page();
    }

    /// <summary>The form of a Pending survey (BM3).</summary>
    public sealed class SurveyInput
    {
        /// <summary>Criterion Id → score chosen, 1 to 5; a criterion left out has no entry or null.</summary>
        public Dictionary<int, int?> Scores { get; set; } = new();

        /// <summary>"Ý kiến khác"; optional.</summary>
        public string? Comment { get; set; }
    }
}
