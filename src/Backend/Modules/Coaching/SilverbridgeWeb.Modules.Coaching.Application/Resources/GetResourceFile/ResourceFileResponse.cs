namespace SilverbridgeWeb.Modules.Coaching.Application.Resources.GetResourceFile;

/// <param name="Content">The caller disposes it.</param>
public sealed record ResourceFileResponse(Stream Content, string FileName, string ContentType);
