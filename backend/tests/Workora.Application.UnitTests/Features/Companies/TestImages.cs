using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Workora.Application.UnitTests.Features.Companies;

/// <summary>Small PNG and JPEG files made in memory for the logo tests.</summary>
internal static class TestImages
{
    /// <summary>A red-to-blue RGB (or RGBA, half transparent on the right) PNG; rows use the Sub and Paeth filters.</summary>
    public static byte[] Png(int width, int height, bool alpha = false, bool interlaced = false)
    {
        var channels = alpha ? 4 : 3;
        var raw = new MemoryStream();
        for (var y = 0; y < height; y++)
        {
            var row = new byte[width * channels];
            for (var x = 0; x < width; x++)
            {
                row[x * channels] = (byte)(255 - x * 40);
                row[x * channels + 1] = (byte)(y * 30);
                row[x * channels + 2] = (byte)(x * 40);
                if (alpha) row[x * channels + 3] = (byte)(x < width / 2 ? 255 : 128);
            }

            // Sub filter on even rows, none on odd rows.
            var filter = (byte)(y % 2 == 0 ? 1 : 0);
            raw.WriteByte(filter);
            for (var i = 0; i < row.Length; i++)
            {
                raw.WriteByte(filter == 1 ? (byte)(row[i] - (i >= channels ? row[i - channels] : 0)) : row[i]);
            }
        }

        var compressed = new MemoryStream();
        using (var z = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true)) raw.WriteTo(z);
        var ihdr = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(ihdr, width);
        BinaryPrimitives.WriteInt32BigEndian(ihdr.AsSpan(4), height);
        ihdr[8] = 8;
        ihdr[9] = (byte)(alpha ? 6 : 2);
        ihdr[12] = (byte)(interlaced ? 1 : 0);
        var png = new MemoryStream();
        png.Write(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A });
        Chunk(png, "IHDR", ihdr);
        Chunk(png, "IDAT", compressed.ToArray());
        Chunk(png, "IEND", Array.Empty<byte>());
        return png.ToArray();
    }

    /// <summary>The start of a baseline JPEG of the given size and colour components (enough for its frame header to be read).</summary>
    public static byte[] Jpeg(int width, int height, int components = 3)
    {
        var b = new List<byte> { 0xFF, 0xD8, 0xFF, 0xE0, 0x00, 0x10 };
        b.AddRange(Encoding.ASCII.GetBytes("JFIF\0"));
        b.AddRange(new byte[] { 1, 1, 0, 0, 1, 0, 1, 0, 0 });
        b.AddRange(new byte[] { 0xFF, 0xC0, 0x00, (byte)(8 + components * 3), 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, (byte)components });
        for (var c = 0; c < components; c++) b.AddRange(new byte[] { (byte)(c + 1), 0x11, 0 });
        b.AddRange(new byte[] { 0xFF, 0xD9 });
        return b.ToArray();
    }

    private static void Chunk(Stream s, string type, byte[] data)
    {
        var length = new byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        s.Write(length);
        s.Write(Encoding.ASCII.GetBytes(type));
        s.Write(data);
        s.Write(new byte[4]); // the reader does not check the CRC
    }
}
