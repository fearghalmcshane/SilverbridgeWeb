using System.Text.RegularExpressions;
using FluentAssertions;

namespace SilverbridgeWeb.WebUI.ComponentTests;

/// <summary>
/// Blazor adds the CSS scope only to plain elements in the component's own markup. A scoped rule for a class passed to a
/// MudBlazor component (<c>&lt;MudCard Class="x"&gt;</c>) never matches unless it starts with <c>::deep</c>.
/// </summary>
public sealed partial class ScopedCssTests
{
    private static readonly string WebUiPath = Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "SilverbridgeWeb.WebUI"));

    private static readonly string[] _folders = ["Components", "Layout", "Pages"];

    [Fact]
    public void RulesForMudBlazorComponentClassesUseDeep()
    {
        List<string> unreachable = [];

        foreach (string cssPath in GetScopedStylesheets())
        {
            string markup = File.ReadAllText(Path.ChangeExtension(cssPath, null));
            HashSet<string> componentClasses = [.. ComponentTag().Matches(markup)
                .SelectMany(tag => ClassAttribute().Matches(tag.Value))
                .SelectMany(attribute => ClassName().Matches(attribute.Groups[1].Value))
                .Select(name => name.Value)];
            componentClasses.ExceptWith(ElementClassAttribute().Matches(markup)
                .SelectMany(attribute => ClassName().Matches(attribute.Groups[1].Value))
                .Select(name => name.Value));

            string css = Comment().Replace(File.ReadAllText(cssPath), string.Empty);
            unreachable.AddRange(Selector().Matches(css)
                .SelectMany(match => match.Groups[1].Value.Split(','))
                .Select(selector => selector.Split("::deep")[0])
                .SelectMany(selector => SelectorClass().Matches(selector))
                .Select(match => match.Groups[1].Value)
                .Where(componentClasses.Contains)
                .Select(name => $"{Path.GetFileName(cssPath)}: .{name}"));
        }

        unreachable.Should().BeEmpty("these rules need ::deep, or a plain element instead of a MudBlazor component");
    }

    [Fact]
    public void ComponentsUsingDeepRenderAPlainElementToScopeFrom()
    {
        IEnumerable<string> withoutElement = GetScopedStylesheets()
            .Where(cssPath => File.ReadAllText(cssPath).Contains("::deep", StringComparison.Ordinal))
            .Where(cssPath => !PlainElement().IsMatch(File.ReadAllText(Path.ChangeExtension(cssPath, null))))
            .Select(cssPath => Path.GetFileName(cssPath));

        withoutElement.Should().BeEmpty("::deep only reaches descendants of an element in the component's own markup");
    }

    private static IEnumerable<string> GetScopedStylesheets() =>
        _folders.SelectMany(folder =>
            Directory.EnumerateFiles(Path.Combine(WebUiPath, folder), "*.razor.css", SearchOption.AllDirectories));

    [GeneratedRegex("""<Mud\w+(?:"[^"]*"|[^>"])*>""")]
    private static partial Regex ComponentTag();

    [GeneratedRegex("""\bClass="([^"]*)"(?!\w)""")]
    private static partial Regex ClassAttribute();

    [GeneratedRegex("""\bclass="([^"]*)"(?!\w)""")]
    private static partial Regex ElementClassAttribute();

    [GeneratedRegex("""(?<![\w@-])[a-z][\w-]*""")]
    private static partial Regex ClassName();

    [GeneratedRegex("""/\*.*?\*/""", RegexOptions.Singleline)]
    private static partial Regex Comment();

    [GeneratedRegex("""([^{}]+)\{""")]
    private static partial Regex Selector();

    [GeneratedRegex("""\.([a-z][\w-]*)""")]
    private static partial Regex SelectorClass();

    [GeneratedRegex("""^\s*<(div|section|header|article|nav|button)\b""", RegexOptions.Multiline)]
    private static partial Regex PlainElement();
}
