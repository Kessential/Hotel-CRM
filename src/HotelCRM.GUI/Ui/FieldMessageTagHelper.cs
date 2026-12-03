using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace HotelCRM.GUI.Ui;

/// <summary>
/// The error message under a field: <c>&lt;hc-error for="Input.FullName" /&gt;</c>, written right after the
/// field. Renders <c>&lt;div class="invalid-feedback" id="Input_FullName-error"&gt;</c> with the first
/// ModelState error of that field, or nothing when the field is fine. Bootstrap shows it because the field
/// before it has <c>is-invalid</c> (<see cref="FieldErrorTagHelper"/>); the same id links the two.
/// </summary>
[HtmlTargetElement("hc-error", Attributes = "for", TagStructure = TagStructure.WithoutEndTag)]
public sealed class FieldMessageTagHelper : TagHelper
{
    private readonly IHtmlGenerator _generator;

    public FieldMessageTagHelper(IHtmlGenerator generator)
    {
        _generator = generator;
    }

    [HtmlAttributeName("for")]
    public ModelExpression For { get; set; } = null!;

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = null!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        string name = ViewContext.ViewData.TemplateInfo.GetFullHtmlFieldName(For.Name);
        string? error = FieldErrorTagHelper.FirstError(ViewContext, name);
        if (error is null)
        {
            output.SuppressOutput();
            return;
        }

        output.TagName = "div";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", "invalid-feedback");
        output.Attributes.SetAttribute("id", FieldErrorTagHelper.MessageId(_generator, name));
        output.Content.SetContent(error); // SetContent encodes: the message may repeat what the user typed
    }
}
