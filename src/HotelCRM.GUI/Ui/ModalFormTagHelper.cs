using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Turns a POST form into the shared add/edit/delete modal (09-giao-dien.md 1, "Thêm, sửa, xóa"). The page
/// writes only the form and its fields:
/// <code>
/// &lt;form method="post" asp-page-handler="Create" hc-modal="m-add" hc-modal-title="Thêm khách hàng"&gt;
///     ...fields...
/// &lt;/form&gt;
/// </code>
/// and gets the Bootstrap modal around it: header with the title and a close button, the fields in the
/// body, then "Thực hiện" (submit) and "Hủy bỏ" (close); a danger modal names its action and closes with "Quay lại". A button with <c>data-bs-toggle="modal"
/// data-bs-target="#m-add"</c> opens it. The form tag helper still adds the antiforgery token.
/// </summary>
[HtmlTargetElement("form", Attributes = ModalAttribute)]
public sealed class ModalFormTagHelper : TagHelper
{
    private const string ModalAttribute = "hc-modal";

    /// <summary>
    /// Hidden field that tells the page which modal a POST came from. Success redirects to a GET (the toast
    /// says what was done), so a POST from this modal that renders the page again has failed or needs more
    /// input (a field error, a refused rule): the modal opens again with what the user typed.
    /// </summary>
    public const string SourceField = "_modal";

    /// <summary>Id of the modal, the target of the button that opens it.</summary>
    [HtmlAttributeName(ModalAttribute)]
    public string Id { get; set; } = "";

    /// <summary>Title; for a delete or cancel modal a question, e.g. "Xóa khách Trần Minh Đức?".</summary>
    [HtmlAttributeName("hc-modal-title")]
    public string Title { get; set; } = "";

    /// <summary>
    /// Delete, cancel or lock: the submit button turns red and the close button reads "Quay lại", because "Hủy bỏ"
    /// beside "Hủy đặt phòng" would be read as the same action.
    /// </summary>
    [HtmlAttributeName("hc-modal-danger")]
    public bool Danger { get; set; }

    /// <summary>Label of the submit button; a danger modal names the action, e.g. "Hủy đặt phòng".</summary>
    [HtmlAttributeName("hc-modal-submit-text")]
    public string SubmitText { get; set; } = "Thực hiện";

    /// <summary>"Thực hiện" is locked until the form has what it needs, e.g. a preview.</summary>
    [HtmlAttributeName("hc-modal-submit-disabled")]
    public bool SubmitDisabled { get; set; }

    /// <summary>
    /// The modal opens with the page, filled by the server, as after a refused POST: e.g. frm203 opened from a free
    /// room of the room map.
    /// </summary>
    [HtmlAttributeName("hc-modal-open")]
    public bool Open { get; set; }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        // The server is the one place that checks the fields and shows the error next to them, so the
        // browser's own pop-up checks (type="email", required) are switched off.
        output.Attributes.SetAttribute("novalidate", "novalidate");

        var modal = new TagBuilder("div");
        modal.AddCssClass("modal fade");
        modal.Attributes["id"] = Id;
        modal.Attributes["tabindex"] = "-1";
        modal.Attributes["aria-labelledby"] = Id + "-title";
        modal.Attributes["aria-hidden"] = "true";
        if (Open || CameFromThisModal())
        {
            modal.Attributes["data-hc-reopen"] = "true"; // form.js shows it again on load
        }

        var title = new TagBuilder("h2");
        title.AddCssClass("modal-title");
        title.Attributes["id"] = Id + "-title";
        title.InnerHtml.Append(Title);

        // Bootstrap's own structure: modal > dialog > content > header, then the form holds body and footer
        // so the submit button is inside it.
        output.PreElement.AppendHtml(modal.RenderStartTag());
        output.PreElement.AppendHtml("<div class=\"modal-dialog modal-dialog-centered\"><div class=\"modal-content\">");
        output.PreElement.AppendHtml("<div class=\"modal-header\">");
        output.PreElement.AppendHtml(title);
        output.PreElement.AppendHtml("<button type=\"button\" class=\"btn-close\" data-bs-dismiss=\"modal\" aria-label=\"Đóng\"></button></div>");

        var source = new TagBuilder("input") { TagRenderMode = TagRenderMode.SelfClosing };
        source.Attributes["type"] = "hidden";
        source.Attributes["name"] = SourceField;
        source.Attributes["value"] = Id;
        output.PreContent.AppendHtml("<div class=\"modal-body\">");
        output.PreContent.AppendHtml(source);

        var submit = new TagBuilder("button");
        submit.AddCssClass(Danger ? "btn btn-danger" : "btn btn-primary");
        submit.Attributes["type"] = "submit";
        if (SubmitDisabled)
        {
            submit.Attributes["disabled"] = "disabled";
        }

        submit.InnerHtml.Append(SubmitText);
        string closeText = Danger ? "Quay lại" : "Hủy bỏ";
        output.PostContent.AppendHtml("</div><div class=\"modal-footer\">");
        output.PostContent.AppendHtml(submit);
        output.PostContent.AppendHtml($"<button type=\"button\" class=\"btn btn-outline-secondary\" data-bs-dismiss=\"modal\">{closeText}</button></div>");

        output.PostElement.AppendHtml("</div></div>");
        output.PostElement.AppendHtml(modal.RenderEndTag());
    }

    private bool CameFromThisModal()
    {
        HttpRequest request = ViewContext.HttpContext.Request;
        return HttpMethods.IsPost(request.Method)
            && request.HasFormContentType
            && request.Form[SourceField] == Id;
    }
}
