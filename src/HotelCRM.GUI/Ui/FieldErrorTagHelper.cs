using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// Marks a field that has an error in ModelState (09-giao-dien.md 1, "Kiểm tra dữ liệu hai lớp"): adds
/// Bootstrap's <c>is-invalid</c> (red border), <c>aria-invalid</c>, and <c>aria-describedby</c> pointing
/// at the message that <see cref="FieldMessageTagHelper"/> writes under it, so a screen reader reads the
/// error with the field. Works on every <c>input</c>, <c>select</c>, <c>textarea</c> that has
/// <c>asp-for</c>; the page writes nothing extra on the field.
/// </summary>
[HtmlTargetElement("input", Attributes = "asp-for")]
[HtmlTargetElement("select", Attributes = "asp-for")]
[HtmlTargetElement("textarea", Attributes = "asp-for")]
public sealed class FieldErrorTagHelper : TagHelper
{
    private readonly IHtmlGenerator _generator;

    public FieldErrorTagHelper(IHtmlGenerator generator)
    {
        _generator = generator;
    }

    [HtmlAttributeName("asp-for")]
    public ModelExpression For { get; set; } = null!;

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        string name = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);
        if (FirstError(ViewContext, name) is null)
        {
            return;
        }

        output.AddClass("is-invalid", HtmlEncoder.Default);
        output.Attributes.SetAttribute("aria-invalid", "true");

        // Keep a hint the page already linked (e.g. "Đổi giá chỉ áp dụng cho đặt phòng mới").
        string messageId = MessageId(_generator, name);
        string describedBy = output.Attributes.TryGetAttribute("aria-describedby", out TagHelperAttribute? hint)
            ? hint.Value + " " + messageId
            : messageId;
        output.Attributes.SetAttribute("aria-describedby", describedBy);
    }

    /// <summary>First error of the field, or null when it has none.</summary>
    internal static string? FirstError(ViewContext viewContext, string fullName)
    {
        return viewContext.ViewData.ModelState.TryGetValue(fullName, out var entry) && entry.Errors.Count > 0
            ? entry.Errors[0].ErrorMessage
            : null;
    }

    /// <summary>Id of the message under a field: the field's own id (as asp-for makes it) plus "-error".</summary>
    internal static string MessageId(IHtmlGenerator generator, string fullName)
    {
        return TagBuilder.CreateSanitizedId(fullName, generator.IdAttributeDotReplacement) + "-error";
    }
}
