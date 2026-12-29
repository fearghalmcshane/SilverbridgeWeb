using SilverbridgeWeb.Modules.Coaching.Domain.Library;

namespace SilverbridgeWeb.Modules.Coaching.Domain.Resources;

/// <param name="Link">For links only.</param>
/// <param name="Body">For guides only, in Markdown.</param>
public sealed record ResourceContent(
    string Title,
    string Summary,
    ResourceCategory Category,
    Audience Audience,
    string? Link,
    string? Body);
