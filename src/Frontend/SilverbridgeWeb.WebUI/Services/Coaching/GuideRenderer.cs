using Markdig;
using Markdig.Renderers.Html;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;

namespace SilverbridgeWeb.WebUI.Services.Coaching;

/// <summary>Turns a guide written by a coach into HTML that is safe to show to other coaches.</summary>
internal static class GuideRenderer
{
    // Not UseAdvancedExtensions: its generic attributes would let a guide add its own event handlers.
    private static readonly MarkdownPipeline _pipeline = new MarkdownPipelineBuilder()
        .DisableHtml()
        .UsePipeTables()
        .UseAutoLinks()
        .Build();

    public static string Render(string? markdown)
    {
        MarkdownDocument document = Markdown.Parse(markdown ?? string.Empty, _pipeline);

        // The page has the only h1.
        foreach (HeadingBlock heading in document.Descendants<HeadingBlock>())
        {
            heading.Level = Math.Min(heading.Level + 1, 6);
        }

        foreach (LinkInline link in document.Descendants<LinkInline>())
        {
            link.GetDynamicUrl = null;
            if (!IsSafe(link.Url, link.IsImage))
            {
                link.Url = string.Empty;
            }
            else if (!link.IsImage)
            {
                link.GetAttributes().AddProperty("rel", "noopener noreferrer");
            }
        }

        foreach (AutolinkInline link in document.Descendants<AutolinkInline>())
        {
            if (!link.IsEmail && !IsSafe(link.Url, isImage: false))
            {
                link.Url = string.Empty;
            }
        }

        return document.ToHtml(_pipeline);
    }

    private static bool IsSafe(string? url, bool isImage) =>
        Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || !isImage && uri.Scheme is "http" or "mailto");
}
