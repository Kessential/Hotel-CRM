using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using HotelCRM.BLL.Segments;
using HotelCRM.BLL.Services;
using HotelCRM.Domain.Campaigns;
using HotelCRM.Domain.Customers;
using HotelCRM.Domain.Interfaces;
using HotelCRM.Domain.Staff;
using HotelCRM.GUI.Ui;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace HotelCRM.GUI.Pages;

/// <summary>
/// F8.1 / UC10: care campaigns, Master-Detail (09-giao-dien.md 4.8). Without <c>?id=</c> the page lists the
/// campaigns; with it, it shows one campaign and the customers who received its offer. The administrator and the
/// manager create; every role records answers.
/// </summary>
/// <remarks>
/// A campaign is created in two steps in one modal: "Xem trước" reopens the modal with the customers who would
/// receive the offer; "Thực hiện", enabled from then on, saves the campaign for them. The ids travel in a hidden
/// field with the segment and start date they were computed for, so a changed choice asks for a new preview.
/// </remarks>
public sealed class frm206_nv_campaignModel : PageModel
{
    /// <summary>Line under the page header for those who may not create.</summary>
    public const string LockedReason = "Chỉ Admin, Quản lý xem trước và tạo chương trình.";

    private readonly CampaignService _campaigns;
    private readonly IClock _clock;

    /// <summary>Creates the page with the request's CampaignService and the app clock.</summary>
    public frm206_nv_campaignModel(CampaignService campaigns, IClock clock)
    {
        _campaigns = campaigns;
        _clock = clock;
    }

    /// <summary>Every campaign: the Master table; null on the detail page or when refused.</summary>
    public IReadOnlyList<CampaignRow>? Campaigns { get; private set; }

    /// <summary>The campaign of the detail page (<c>?id=</c>), or null on the list.</summary>
    public CampaignDetail? Detail { get; private set; }

    /// <summary>The registered segments, for the form and the names in the list.</summary>
    public IReadOnlyList<ISegmentStrategy> Segments => _campaigns.GetSegments();

    /// <summary>Whether the employee may preview and create campaigns (Q6).</summary>
    public bool CanCreate { get; private set; }

    /// <summary>The customers who would receive the offer, after "Xem trước"; null before.</summary>
    public CampaignPreview? Preview { get; private set; }

    /// <summary>The moment the page is shown, to say which campaigns are over.</summary>
    public DateTime Now => _clock.Now;

    /// <summary>Fields of the create modal (BM7, head).</summary>
    public CampaignInput Input { get; set; } = new();

    /// <summary>Fields of the answer modal.</summary>
    public ResponseInput ResponseForm { get; set; } = new();

    /// <summary>
    /// The list (<paramref name="id"/> null) or one campaign. A refusal goes back to the parent page with the toast:
    /// home for the list, the list for a campaign.
    /// </summary>
    public IActionResult OnGet(int? id)
    {
        return ErrorHandler.Run(this, () => ShowPage(id), () => id is null
            ? RedirectToPage("/frm001_main")
            : RedirectToPage("/frm206_nv_campaign", new { id = (int?)null }));
    }

    /// <summary>"Xem trước" → <see cref="CampaignService.PreviewTargets"/> (L4); nothing is saved.</summary>
    public IActionResult OnPostPreview([Bind(Prefix = nameof(Input))] CampaignInput input)
    {
        Input = input;
        return ErrorHandler.Run(this, () =>
        {
            CheckSegmentAndDates(input);
            if (!ModelState.IsValid)
            {
                return ShowPage(null);
            }

            Preview = _campaigns.PreviewTargets(HttpContext.GetActor(), input.SegmentCode!, input.StartDate!.Value);
            input.CustomerIds = string.Join(',', Preview.Customers.Select(c => c.CustomerId));
            input.PreviewedFor = input.Choice;
            // The hidden fields show the new values, not the posted ones.
            ModelState.Remove($"{nameof(Input)}.{nameof(input.CustomerIds)}");
            ModelState.Remove($"{nameof(Input)}.{nameof(input.PreviewedFor)}");
            return ShowPage(null);
        }, () => ShowPageAfterRefusal(null));
    }

    /// <summary>"Thực hiện" of the create modal → <see cref="CampaignService.Create"/> for the previewed customers.</summary>
    public IActionResult OnPostCreate([Bind(Prefix = nameof(Input))] CampaignInput input)
    {
        Input = input;
        return ErrorHandler.Run(this, () =>
        {
            CheckSegmentAndDates(input);
            if (string.IsNullOrWhiteSpace(input.Name))
            {
                AddError(nameof(input.Name), "Nhập tên chương trình.");
            }

            if (string.IsNullOrWhiteSpace(input.Offer))
            {
                AddError(nameof(input.Offer), "Nhập nội dung ưu đãi.");
            }

            if (input.EndDate is null)
            {
                AddError(nameof(input.EndDate), "Chọn ngày kết thúc.");
            }

            if (input.Channel is null)
            {
                AddError(nameof(input.Channel), "Chọn kênh gửi.");
            }

            List<int> ids = input.ReadCustomerIds();
            if (ModelState.IsValid && (ids.Count == 0 || input.PreviewedFor != input.Choice))
            {
                AddError(nameof(input.SegmentCode), "Bấm \"Xem trước\" để lấy danh sách khách rồi mới lưu.");
            }

            if (!ModelState.IsValid)
            {
                return ShowPage(null);
            }

            CampaignCreated created = _campaigns.Create(
                HttpContext.GetActor(),
                new CampaignDraft(
                    input.Name!, input.Offer!, input.StartDate!.Value, input.EndDate!.Value, input.SegmentCode!,
                    input.Channel!.Value),
                ids);
            TempData[ToastKeys.Success] = CreatedText(created);
            return RedirectToPage("/frm206_nv_campaign", new { id = created.Id });
        }, () => ShowPageAfterRefusal(null));
    }

    /// <summary>"Thực hiện" of the answer modal → <see cref="CampaignService.RecordResponse"/>.</summary>
    public IActionResult OnPostRecordResponse(int id, [Bind(Prefix = nameof(ResponseForm))] ResponseInput responseForm)
    {
        ResponseForm = responseForm;
        return ErrorHandler.Run(this, () =>
        {
            if (responseForm.CustomerId is not int customerId)
            {
                TempData[ToastKeys.Error] = "Yêu cầu ghi phản hồi thiếu mã khách.";
                return RedirectToPage("/frm206_nv_campaign", new { id });
            }

            if (!ModelState.IsValid)
            {
                return ShowPage(id);
            }

            _campaigns.RecordResponse(HttpContext.GetActor(), id, customerId, responseForm.Response!.Value);
            TempData[ToastKeys.Success] = "Đã ghi phản hồi.";
            return RedirectToPage("/frm206_nv_campaign", new { id });
        }, () => ShowPageAfterRefusal(id));
    }

    /// <summary>Name of a segment code; a campaign of a segment no longer registered shows its code.</summary>
    public string SegmentName(string code)
    {
        return Segments.FirstOrDefault(segment => segment.Code == code)?.DisplayName ?? code;
    }

    /// <summary>Badge "Đang chạy" or "Đã kết thúc".</summary>
    public static StatusBadge StateBadge(bool ended)
    {
        return ended ? new StatusBadge("Đã kết thúc", Tone.Neutral) : new StatusBadge("Đang chạy", Tone.Success);
    }

    /// <summary>Vietnamese name of an answer.</summary>
    public static string ResponseText(CampaignResponse response)
    {
        return response switch
        {
            CampaignResponse.Interested => "Quan tâm",
            CampaignResponse.Booked => "Đã đặt phòng",
            _ => "Từ chối",
        };
    }

    /// <summary>Badge of an answer, "Chưa phản hồi" when there is none.</summary>
    public static StatusBadge ResponseBadge(CampaignResponse? response)
    {
        if (response is not { } answer)
        {
            return new StatusBadge("Chưa phản hồi", Tone.Neutral);
        }

        Tone tone = answer switch
        {
            CampaignResponse.Interested => Tone.Info,
            CampaignResponse.Booked => Tone.Success,
            _ => Tone.Danger,
        };
        return new StatusBadge(ResponseText(answer), tone);
    }

    /// <summary>Values a row button puts in the answer modal (form.js).</summary>
    public static string ResponseValues(CampaignTargetRow target)
    {
        return JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["ResponseForm.CustomerId"] = target.CustomerId.ToString(CultureInfo.InvariantCulture),
            ["ResponseForm.Response"] = target.Response?.ToString() ?? "",
        });
    }

    // "Đã tạo chương trình cho 5 khách. Bỏ ra: Nguyễn Văn A (đang khiếu nại)." (UC10 flow A4a)
    private static string CreatedText(CampaignCreated created)
    {
        string text = $"Đã tạo chương trình cho {Fmt.Number(created.TargetCount)} khách.";
        if (created.Excluded.Count == 0)
        {
            return text;
        }

        IEnumerable<string> excluded = created.Excluded.Select(customer =>
        {
            string reason = customer.Reason switch
            {
                CampaignExclusion.NotInSegment => "không còn thuộc phân khúc",
                CampaignExclusion.NoConsent => "không đồng ý nhận ưu đãi",
                _ => "đang khiếu nại",
            };
            return $"{customer.FullName} ({reason})";
        });
        return $"{text} Bỏ ra: {string.Join(", ", excluded)}.";
    }

    // What both steps need: the segment and a start date, and an end date that is not before it.
    private void CheckSegmentAndDates(CampaignInput input)
    {
        if (string.IsNullOrWhiteSpace(input.SegmentCode))
        {
            AddError(nameof(input.SegmentCode), "Chọn phân khúc khách.");
        }

        if (input.StartDate is null)
        {
            AddError(nameof(input.StartDate), "Chọn ngày bắt đầu.");
        }

        if (input.StartDate is { } start && input.EndDate is { } end && end.Date < start.Date)
        {
            AddError(nameof(input.EndDate), "Ngày kết thúc phải bằng hoặc sau ngày bắt đầu.");
        }
    }

    private void AddError(string field, string message)
    {
        ModelState.AddModelError($"{nameof(Input)}.{field}", message);
    }

    private IActionResult ShowPage(int? id)
    {
        Employee actor = HttpContext.GetActor();
        CanCreate = actor.CanCreateCampaigns();
        if (id is int campaignId)
        {
            Detail = _campaigns.GetDetail(campaignId);
        }
        else
        {
            Campaigns = _campaigns.GetAll();
        }

        return Page();
    }

    // After a refused POST the modal opens again over the page, so the page's data is loaded again. If that load is
    // refused too (the campaign is gone), go to the list.
    private IActionResult ShowPageAfterRefusal(int? id)
    {
        return ErrorHandler.Run(this, () => ShowPage(id), () => RedirectToPage("/frm206_nv_campaign", new { id = (int?)null }));
    }

    /// <summary>Create form fields (BM7, head). Checked in the handlers, since the two steps need different ones.</summary>
    public sealed class CampaignInput
    {
        /// <summary>Name of the campaign.</summary>
        public string? Name { get; set; }

        /// <summary>Offer sent to the customers.</summary>
        public string? Offer { get; set; }

        /// <summary>First day; the segment is evaluated for it.</summary>
        public DateTime? StartDate { get; set; }

        /// <summary>Last day on which answers can be recorded.</summary>
        public DateTime? EndDate { get; set; }

        /// <summary>Code of the chosen segment.</summary>
        public string? SegmentCode { get; set; }

        /// <summary>Channel the offer is sent through.</summary>
        public ContactChannel? Channel { get; set; }

        /// <summary>Hidden: ids of the previewed customers, separated by commas.</summary>
        public string? CustomerIds { get; set; }

        /// <summary>Hidden: the <see cref="Choice"/> the preview was computed for.</summary>
        public string? PreviewedFor { get; set; }

        /// <summary>What decides who is in the preview: the segment and the start date.</summary>
        public string Choice => $"{SegmentCode}|{StartDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}";

        /// <summary>The ids of <see cref="CustomerIds"/>; a piece that is no number is dropped.</summary>
        public List<int> ReadCustomerIds()
        {
            var ids = new List<int>();
            foreach (string piece in (CustomerIds ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(piece, NumberStyles.None, CultureInfo.InvariantCulture, out int id))
                {
                    ids.Add(id);
                }
            }

            return ids;
        }
    }

    /// <summary>Answer form. The campaign is the page's <c>?id=</c>.</summary>
    public sealed class ResponseInput
    {
        /// <summary>Customer of the row.</summary>
        public int? CustomerId { get; set; }

        /// <summary>What the customer answered.</summary>
        [Required(ErrorMessage = "Chọn phản hồi.")]
        public CampaignResponse? Response { get; set; }
    }
}
