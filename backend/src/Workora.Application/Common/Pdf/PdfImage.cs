using System.Buffers.Binary;
using System.IO.Compression;

namespace Workora.Application.Common.Pdf;

/// <summary>
/// A PNG or JPEG picture ready to place in a <see cref="SimplePdf"/>. A JPEG is embedded as it is; a PNG is decoded to RGB
/// with its transparency as a soft mask. Interlaced PNGs and CMYK JPEGs are not supported.
/// </summary>
public sealed class PdfImage
{
    /// <summary>The most pixels a picture may have (2000 x 2000).</summary>
    public const int MaxPixels = 4_000_000;

    private PdfImage(int width, int height, string colorSpace, string filter, byte[] data, byte[]? alpha)
    {
        Width = width;
        Height = height;
        ColorSpace = colorSpace;
        Filter = filter;
        Data = data;
        Alpha = alpha;
    }

    /// <summary>Width in pixels.</summary>
    public int Width { get; }

    /// <summary>Height in pixels.</summary>
    public int Height { get; }

    internal string ColorSpace { get; }

    internal string Filter { get; }

    internal byte[] Data { get; }

    /// <summary>The transparency as compressed 8-bit gray, or null when the picture is opaque.</summary>
    internal byte[]? Alpha { get; }

    /// <summary>"image/png" or "image/jpeg" from the file's first bytes, or null for anything else.</summary>
    public static string? ContentType(ReadOnlySpan<byte> bytes) =>
        bytes.Length >= 8 && bytes[..8].SequenceEqual(PngSignature) ? "image/png"
        : bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF ? "image/jpeg"
        : null;

    /// <summary>The picture, or null when it is not a PNG or JPEG this class can place.</summary>
    public static PdfImage? Load(byte[] bytes)
    {
        try
        {
            return ContentType(bytes) switch
            {
                "image/png" => Png(bytes),
                "image/jpeg" => Jpeg(bytes),
                _ => null,
            };
        }
        catch (Exception e) when (e is InvalidDataException or IndexOutOfRangeException or ArgumentException or OverflowException)
        {
            return null;
        }
    }

    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    private static PdfImage? Jpeg(byte[] b)
    {
        var i = 2;
        while (i + 4 <= b.Length)
        {
            if (b[i] != 0xFF) return null;
            var marker = b[i + 1];
            if (marker == 0xFF) { i++; continue; }
            if (marker is 0xD8 or 0x01 or (>= 0xD0 and <= 0xD7)) { i += 2; continue; }
            if (marker is 0xD9 or 0xDA) return null;
            var length = (b[i + 2] << 8) | b[i + 3];
            // Baseline, extended or progressive Huffman frames.
            if (marker is 0xC0 or 0xC1 or 0xC2)
            {
                var height = (b[i + 5] << 8) | b[i + 6];
                var width = (b[i + 7] << 8) | b[i + 8];
                var components = b[i + 9];
                if (width == 0 || height == 0 || (long)width * height > MaxPixels) return null;
                var space = components switch { 1 => "/DeviceGray", 3 => "/DeviceRGB", _ => null };
                return space == null ? null : new PdfImage(width, height, space, "/DCTDecode", b, null);
            }

            i += 2 + length;
        }

        return null;
    }

    private static PdfImage? Png(byte[] b)
    {
        int width = 0, height = 0, depth = 0, colorType = -1;
        byte[]? palette = null, transparency = null;
        using var idat = new MemoryStream();
        var i = 8;
        while (i + 8 <= b.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(i));
            var type = System.Text.Encoding.ASCII.GetString(b, i + 4, 4);
            if (length < 0 || i + 12 + length > b.Length) return null;
            var data = b.AsSpan(i + 8, length);
            switch (type)
            {
                case "IHDR":
                    width = BinaryPrimitives.ReadInt32BigEndian(data);
                    height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                    depth = data[8];
                    colorType = data[9];
                    if (data[12] != 0) return null; // interlaced
                    break;
                case "PLTE": palette = data.ToArray(); break;
                case "tRNS": transparency = data.ToArray(); break;
                case "IDAT": idat.Write(data); break;
                case "IEND": i = b.Length; continue;
            }

            i += 12 + length;
        }

        if (width <= 0 || height <= 0 || (long)width * height > MaxPixels) return null;
        var channels = colorType switch { 0 => 1, 2 => 3, 3 => 1, 4 => 2, 6 => 4, _ => 0 };
        var validDepth = colorType switch
        {
            0 => depth is 1 or 2 or 4 or 8 or 16,
            3 => depth is 1 or 2 or 4 or 8,
            _ => depth is 8 or 16,
        };
        if (channels == 0 || !validDepth || (colorType == 3 && palette == null)) return null;

        var rowBytes = (width * channels * depth + 7) / 8;
        var bpp = Math.Max(1, channels * depth / 8);
        var raw = new byte[(rowBytes + 1) * height];
        idat.Position = 0;
        using (var z = new ZLibStream(idat, CompressionMode.Decompress))
        {
            var read = 0;
            while (read < raw.Length)
            {
                var n = z.Read(raw, read, raw.Length - read);
                if (n == 0) return null;
                read += n;
            }
        }

        var rgb = new byte[width * height * 3];
        var alpha = new byte[width * height];
        var opaque = true;
        var prior = new byte[rowBytes];
        var row = new byte[rowBytes];
        var max = (1 << Math.Min(depth, 8)) - 1;
        for (var y = 0; y < height; y++)
        {
            var offset = y * (rowBytes + 1);
            Unfilter(raw[offset], raw.AsSpan(offset + 1, rowBytes), row, prior, bpp);
            for (var x = 0; x < width; x++)
            {
                int r, g, bl, a = 255;
                switch (colorType)
                {
                    case 0:
                    {
                        var v = Sample(row, x, depth);
                        r = g = bl = v * 255 / max;
                        if (transparency is { Length: >= 2 } && v == (depth == 16 ? transparency[0] : ((transparency[0] << 8) | transparency[1]))) a = 0;
                        break;
                    }
                    case 2:
                    {
                        var s = depth / 8 * 3;
                        r = row[x * s]; g = row[x * s + s / 3]; bl = row[x * s + 2 * s / 3];
                        if (transparency is { Length: >= 6 } && depth == 8 && r == transparency[1] && g == transparency[3] && bl == transparency[5]) a = 0;
                        break;
                    }
                    case 3:
                    {
                        var p = Sample(row, x, depth);
                        if (p * 3 + 2 >= palette!.Length) return null;
                        r = palette[p * 3]; g = palette[p * 3 + 1]; bl = palette[p * 3 + 2];
                        if (transparency != null && p < transparency.Length) a = transparency[p];
                        break;
                    }
                    case 4:
                    {
                        var s = depth / 8 * 2;
                        r = g = bl = row[x * s];
                        a = row[x * s + s / 2];
                        break;
                    }
                    default:
                    {
                        var s = depth / 8 * 4;
                        r = row[x * s]; g = row[x * s + s / 4]; bl = row[x * s + s / 2]; a = row[x * s + 3 * s / 4];
                        break;
                    }
                }

                var at = y * width + x;
                rgb[at * 3] = (byte)r; rgb[at * 3 + 1] = (byte)g; rgb[at * 3 + 2] = (byte)bl;
                alpha[at] = (byte)a;
                if (a != 255) opaque = false;
            }

            (prior, row) = (row, prior);
        }

        return new PdfImage(width, height, "/DeviceRGB", "/FlateDecode", Deflate(rgb), opaque ? null : Deflate(alpha));
    }

    /// <summary>A 1, 2, 4 or 8-bit sample, or the high byte of a 16-bit one.</summary>
    private static int Sample(byte[] row, int x, int depth) => depth switch
    {
        8 => row[x],
        16 => row[x * 2],
        _ => (row[x * depth / 8] >> (8 - depth - x * depth % 8)) & ((1 << depth) - 1),
    };

    private static void Unfilter(byte filter, ReadOnlySpan<byte> line, byte[] row, byte[] prior, int bpp)
    {
        for (var i = 0; i < line.Length; i++)
        {
            int left = i >= bpp ? row[i - bpp] : 0, up = prior[i], upLeft = i >= bpp ? prior[i - bpp] : 0;
            row[i] = (byte)(line[i] + filter switch
            {
                0 => 0,
                1 => left,
                2 => up,
                3 => (left + up) / 2,
                4 => Paeth(left, up, upLeft),
                _ => throw new InvalidDataException(),
            });
        }
    }

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    private static byte[] Deflate(byte[] data)
    {
        using var buffer = new MemoryStream();
        using (var z = new ZLibStream(buffer, CompressionLevel.Optimal, leaveOpen: true)) z.Write(data, 0, data.Length);
        return buffer.ToArray();
    }
}
