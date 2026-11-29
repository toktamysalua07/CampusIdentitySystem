using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.AspNetCore.Razor.TagHelpers;

namespace CampusIdentitySystem.TagHelpers;

/// <summary>
/// &lt;icon name="users" /&gt; → wwwroot/icons/sprite.svg ішіндегі SVG белгішесі.
/// Белгішелер безендіру үшін қолданылады, сондықтан экран оқу құралдарынан жасырылады.
/// </summary>
[HtmlTargetElement("icon", TagStructure = TagStructure.WithoutEndTag)]
public partial class IconTagHelper : TagHelper
{
    public string Name { get; set; } = string.Empty;

    [HtmlAttributeName("class")]
    public string? CssClass { get; set; }

    [ViewContext]
    [HtmlAttributeNotBound]
    public ViewContext ViewContext { get; set; } = default!;

    public override void Process(TagHelperContext context, TagHelperOutput output)
    {
        if (!IconName().IsMatch(Name))
        {
            output.SuppressOutput();
            return;
        }

        var pathBase = ViewContext.HttpContext.Request.PathBase;
        output.TagName = "svg";
        output.TagMode = TagMode.StartTagAndEndTag;
        output.Attributes.SetAttribute("class", string.IsNullOrWhiteSpace(CssClass) ? "icon" : $"icon {CssClass}");
        output.Attributes.SetAttribute("aria-hidden", "true");
        output.Attributes.SetAttribute("focusable", "false");
        output.Content.SetHtmlContent($"<use href=\"{pathBase}/icons/sprite.svg#i-{Name}\"></use>");
    }

    [GeneratedRegex("^[a-z0-9-]{1,40}$")]
    private static partial Regex IconName();
}
