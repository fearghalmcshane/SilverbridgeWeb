namespace SilverbridgeWeb.Modules.Coaching.Domain.Resources;

/// <summary>A file in private storage. It is only ever served through the API, which checks who is asking.</summary>
public sealed record StoredFile(string BlobName, string FileName, string ContentType, long SizeInBytes);
