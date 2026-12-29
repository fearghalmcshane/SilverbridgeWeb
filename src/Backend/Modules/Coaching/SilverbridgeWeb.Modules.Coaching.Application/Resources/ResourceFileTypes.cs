namespace SilverbridgeWeb.Modules.Coaching.Application.Resources;

/// <summary>The files coaches can share. The bytes are checked, not the type the browser claims.</summary>
internal static class ResourceFileTypes
{
    public const long MaxSizeInBytes = 20 * 1024 * 1024;

    private const int HeaderLength = 12;

    private static readonly Dictionary<string, string> _contentTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        [".pdf"] = "application/pdf",
        [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        [".xlsx"] = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
        [".pptx"] = "application/vnd.openxmlformats-officedocument.presentationml.presentation",
        [".jpg"] = "image/jpeg",
        [".jpeg"] = "image/jpeg",
        [".png"] = "image/png",
        [".webp"] = "image/webp"
    };

    /// <returns>The content type to store, or <see langword="null"/> when the file isn't one coaches can share.</returns>
    public static async Task<string?> DetectAsync(Stream content, string fileName, CancellationToken cancellationToken)
    {
        string extension = Path.GetExtension(fileName);
        if (!_contentTypes.TryGetValue(extension, out string? contentType))
        {
            return null;
        }

        byte[] header = new byte[HeaderLength];
        int length = await content.ReadAtLeastAsync(header, HeaderLength, throwOnEndOfStream: false, cancellationToken);
        content.Seek(0, SeekOrigin.Begin);

        return HasSignature(extension, header.AsSpan(0, length)) ? contentType : null;
    }

    private static bool HasSignature(string extension, ReadOnlySpan<byte> header) => extension.ToUpperInvariant() switch
    {
        ".PDF" => header.StartsWith("%PDF-"u8),
        ".DOCX" or ".XLSX" or ".PPTX" => header.StartsWith("PK\x03\x04"u8),
        ".JPG" or ".JPEG" => header.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]),
        ".PNG" => header.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
        ".WEBP" => header.Length == HeaderLength && header.StartsWith("RIFF"u8) && header[8..].SequenceEqual("WEBP"u8),
        _ => false
    };
}
