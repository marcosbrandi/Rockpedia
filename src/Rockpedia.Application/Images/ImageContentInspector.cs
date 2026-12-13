using Rockpedia.Domain.Catalog;

namespace Rockpedia.Application.Images;

/// <summary>Detected image format from the actual bytes, never from a
/// client-supplied file name or content type alone.</summary>
public sealed record InspectedImage(
    string ContentType, string FileExtension, int? Width, int? Height);

/// <summary>
/// Magic-byte validation for uploads (owner-approved design, 2026-12-13):
/// only JPEG, PNG and WebP are accepted. Dimensions are read from the
/// format headers when present; a header that cannot be parsed simply
/// leaves the dimensions unknown instead of rejecting the image.
/// </summary>
public static class ImageContentInspector
{
    public static InspectedImage? Inspect(ReadOnlySpan<byte> content)
    {
        if (content.Length >= 3 &&
            content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
        {
            var (width, height) = ReadJpegDimensions(content);
            return new InspectedImage(
                CatalogImage.JpegContentType, "jpg", width, height);
        }

        if (content.Length >= 8 &&
            content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E &&
            content[3] == 0x47 && content[4] == 0x0D && content[5] == 0x0A &&
            content[6] == 0x1A && content[7] == 0x0A)
        {
            var (width, height) = ReadPngDimensions(content);
            return new InspectedImage(
                CatalogImage.PngContentType, "png", width, height);
        }

        if (content.Length >= 12 &&
            content[0] == (byte)'R' && content[1] == (byte)'I' &&
            content[2] == (byte)'F' && content[3] == (byte)'F' &&
            content[8] == (byte)'W' && content[9] == (byte)'E' &&
            content[10] == (byte)'B' && content[11] == (byte)'P')
        {
            var (width, height) = ReadWebpDimensions(content);
            return new InspectedImage(
                CatalogImage.WebpContentType, "webp", width, height);
        }

        return null;
    }

    private static (int? Width, int? Height) ReadPngDimensions(
        ReadOnlySpan<byte> content)
    {
        // IHDR is the first chunk: length(4) "IHDR" width(4 BE) height(4 BE).
        if (content.Length < 24 ||
            content[12] != (byte)'I' || content[13] != (byte)'H' ||
            content[14] != (byte)'D' || content[15] != (byte)'R')
        {
            return (null, null);
        }

        var width = ReadBigEndianInt32(content, 16);
        var height = ReadBigEndianInt32(content, 20);
        return width > 0 && height > 0 ? (width, height) : (null, null);
    }

    private static (int? Width, int? Height) ReadJpegDimensions(
        ReadOnlySpan<byte> content)
    {
        // Walk segments until a Start Of Frame marker carries the size.
        var offset = 2;
        while (offset + 4 <= content.Length)
        {
            if (content[offset] != 0xFF)
            {
                return (null, null);
            }

            var marker = content[offset + 1];
            if (marker is 0xD8 or 0x01 || marker is >= 0xD0 and <= 0xD7)
            {
                offset += 2;
                continue;
            }

            var segmentLength = (content[offset + 2] << 8) | content[offset + 3];
            if (segmentLength < 2 || offset + 2 + segmentLength > content.Length)
            {
                return (null, null);
            }

            var isStartOfFrame = marker is >= 0xC0 and <= 0xCF &&
                                 marker is not (0xC4 or 0xC8 or 0xCC);
            if (isStartOfFrame && segmentLength >= 7)
            {
                var height = (content[offset + 5] << 8) | content[offset + 6];
                var width = (content[offset + 7] << 8) | content[offset + 8];
                return width > 0 && height > 0 ? (width, height) : (null, null);
            }

            if (marker == 0xDA)
            {
                return (null, null);
            }

            offset += 2 + segmentLength;
        }

        return (null, null);
    }

    private static (int? Width, int? Height) ReadWebpDimensions(
        ReadOnlySpan<byte> content)
    {
        if (content.Length < 21)
        {
            return (null, null);
        }

        var chunk = System.Text.Encoding.ASCII.GetString(content[12..16]);
        switch (chunk)
        {
            case "VP8X" when content.Length >= 30:
                // Canvas size minus one, 24-bit little-endian at 24 and 27.
                var width = 1 + ReadLittleEndian24(content, 24);
                var height = 1 + ReadLittleEndian24(content, 27);
                return (width, height);
            case "VP8L" when content.Length >= 25 && content[20] == 0x2F:
                // 14-bit width-1 then 14-bit height-1 packed after 0x2F.
                var bits = content[21] | (content[22] << 8) |
                           (content[23] << 16) | (content[24] << 24);
                return (1 + (bits & 0x3FFF), 1 + ((bits >> 14) & 0x3FFF));
            case "VP8 " when content.Length >= 30 &&
                             content[23] == 0x9D && content[24] == 0x01 &&
                             content[25] == 0x2A:
                var lossyWidth = (content[26] | (content[27] << 8)) & 0x3FFF;
                var lossyHeight = (content[28] | (content[29] << 8)) & 0x3FFF;
                return lossyWidth > 0 && lossyHeight > 0
                    ? (lossyWidth, lossyHeight)
                    : (null, null);
            default:
                return (null, null);
        }
    }

    private static int ReadBigEndianInt32(ReadOnlySpan<byte> content, int offset) =>
        (content[offset] << 24) | (content[offset + 1] << 16) |
        (content[offset + 2] << 8) | content[offset + 3];

    private static int ReadLittleEndian24(ReadOnlySpan<byte> content, int offset) =>
        content[offset] | (content[offset + 1] << 8) | (content[offset + 2] << 16);
}
