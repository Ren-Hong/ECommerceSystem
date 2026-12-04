namespace ECommerceSystem.Web.Security;

public static class ImageUploadFormat
{
    public const int MaxImageBytes = 4 * 1024 * 1024;

    public static string? Detect(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length > 24 && bytes.StartsWith(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a })
            && bytes[12..].StartsWith("IHDR"u8))
            return "image/png";
        if (bytes.Length > 4 && bytes.StartsWith(new byte[] { 0xff, 0xd8, 0xff })
            && bytes.EndsWith(new byte[] { 0xff, 0xd9 }))
            return "image/jpeg";
        if (bytes.Length > 20 && bytes.StartsWith("RIFF"u8) && bytes[8..].StartsWith("WEBPVP8"u8))
            return "image/webp";
        return null;
    }
}
