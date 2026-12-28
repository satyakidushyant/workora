using System.Globalization;
using System.IO.Compression;
using System.Text;

namespace Workora.Application.Common.Pdf;

/// <summary>
/// A small PDF writer for plain documents such as payslips: A4 pages with text in Helvetica and Helvetica-Bold (the standard fonts every
/// PDF reader has, so nothing is embedded), lines and shaded boxes. Positions are in points from the top-left corner. Text is written in
/// the Windows-1252 set the standard fonts use; characters outside it become "?", except the rupee sign, which is written
/// as "Rs.". Page contents are compressed.
/// </summary>
public sealed class SimplePdf
{
    /// <summary>A4 width in points.</summary>
    public const float PageWidth = 595.28f;

    /// <summary>A4 height in points.</summary>
    public const float PageHeight = 841.89f;

    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    // Advance widths (per 1000 em) of characters 32 to 126, from the fonts' published metrics.
    private static readonly short[] Regular =
    {
        278, 278, 355, 556, 556, 889, 667, 191, 333, 333, 389, 584, 278, 333, 278, 278, 556, 556, 556, 556, 556, 556, 556, 556, 556, 556,
        278, 278, 584, 584, 584, 556, 1015, 667, 667, 722, 722, 667, 611, 778, 722, 278, 500, 667, 556, 833, 722, 778, 667, 778, 722, 667,
        611, 722, 667, 944, 667, 667, 611, 278, 278, 278, 469, 556, 333, 556, 556, 500, 556, 556, 278, 556, 556, 222, 222, 500, 222, 833,
        556, 556, 556, 556, 333, 500, 278, 556, 500, 722, 500, 500, 500, 334, 260, 334, 584,
    };

    private static readonly short[] Bold =
    {
        278, 333, 474, 556, 556, 889, 722, 238, 333, 333, 389, 584, 278, 333, 278, 278, 556, 556, 556, 556, 556, 556, 556, 556, 556, 556,
        333, 333, 584, 584, 584, 611, 975, 722, 722, 722, 722, 667, 611, 778, 722, 278, 556, 722, 611, 833, 722, 778, 667, 778, 722, 667,
        611, 722, 667, 944, 667, 667, 611, 333, 278, 333, 584, 556, 333, 556, 611, 556, 611, 556, 333, 611, 611, 278, 278, 556, 278, 889,
        611, 611, 611, 611, 389, 556, 333, 611, 556, 778, 556, 556, 500, 389, 280, 389, 584,
    };

    // Windows-1252 places of common characters outside Latin-1.
    private static readonly Dictionary<char, byte> Cp1252 = new()
    {
        ['€'] = 0x80, ['‚'] = 0x82, ['„'] = 0x84, ['…'] = 0x85, ['‘'] = 0x91, ['’'] = 0x92, ['“'] = 0x93, ['”'] = 0x94, ['•'] = 0x95,
        ['–'] = 0x96, ['—'] = 0x97, ['™'] = 0x99,
    };

    private readonly List<StringBuilder> _pages = new();
    private readonly List<PdfImage> _images = new();
    private StringBuilder _page = null!;

    /// <summary>Starts a document with one empty page.</summary>
    public SimplePdf() => NewPage();

    /// <summary>How many pages the document has.</summary>
    public int PageCount => _pages.Count;

    /// <summary>Adds a page; drawing goes on it from now on.</summary>
    public void NewPage()
    {
        _page = new StringBuilder();
        _pages.Add(_page);
    }

    /// <summary>Writes text with its baseline at <paramref name="y"/>; gray is 0 (black) to 1 (white).</summary>
    public void Text(float x, float y, string text, float size, bool bold = false, float gray = 0f)
    {
        if (string.IsNullOrEmpty(text)) return;
        _page.Append("BT ").Append(N(gray)).Append(" g /").Append(bold ? "F2 " : "F1 ").Append(N(size)).Append(" Tf ")
            .Append(N(x)).Append(' ').Append(N(PageHeight - y)).Append(" Td ").Append(Literal(text)).Append(" Tj ET\n");
    }

    /// <summary>Writes text that ends at <paramref name="right"/>.</summary>
    public void TextRight(float right, float y, string text, float size, bool bold = false, float gray = 0f) =>
        Text(right - Width(text, size, bold), y, text, size, bold, gray);

    /// <summary>Writes text centred on <paramref name="center"/>.</summary>
    public void TextCenter(float center, float y, string text, float size, bool bold = false, float gray = 0f) =>
        Text(center - Width(text, size, bold) / 2, y, text, size, bold, gray);

    /// <summary>Places a picture in the box whose top-left corner is (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public void Image(PdfImage image, float x, float y, float width, float height)
    {
        var index = _images.IndexOf(image);
        if (index < 0)
        {
            _images.Add(image);
            index = _images.Count - 1;
        }

        _page.Append("q ").Append(N(width)).Append(" 0 0 ").Append(N(height)).Append(' ').Append(N(x)).Append(' ').Append(N(PageHeight - y - height))
            .Append(" cm /Im").Append(index).Append(" Do Q\n");
    }

    /// <summary>The size of <paramref name="image"/> scaled down (never up) to fit the box, keeping its proportions.</summary>
    public static (float Width, float Height) FitImage(PdfImage image, float maxWidth, float maxHeight)
    {
        var scale = Math.Min(1f, Math.Min(maxWidth / image.Width, maxHeight / image.Height));
        return (image.Width * scale, image.Height * scale);
    }

    /// <summary>Draws a straight line.</summary>
    public void Line(float x1, float y1, float x2, float y2, float width = 0.5f, float gray = 0.6f) =>
        _page.Append(N(gray)).Append(" G ").Append(N(width)).Append(" w ").Append(N(x1)).Append(' ').Append(N(PageHeight - y1)).Append(" m ")
            .Append(N(x2)).Append(' ').Append(N(PageHeight - y2)).Append(" l S\n");

    /// <summary>Fills a box whose top-left corner is (<paramref name="x"/>, <paramref name="y"/>).</summary>
    public void Fill(float x, float y, float width, float height, float gray = 0.94f) =>
        _page.Append(N(gray)).Append(" g ").Append(N(x)).Append(' ').Append(N(PageHeight - y - height)).Append(' ').Append(N(width)).Append(' ')
            .Append(N(height)).Append(" re f\n");

    /// <summary>How wide the text is at this size, in points.</summary>
    public static float Width(string text, float size, bool bold = false)
    {
        var widths = bold ? Bold : Regular;
        var total = 0;
        foreach (var c in Plain(text)) total += c is >= ' ' and <= '~' ? widths[c - ' '] : 556;
        return total * size / 1000f;
    }

    /// <summary>The text, cut with "..." when it is wider than <paramref name="maxWidth"/>.</summary>
    public static string Fit(string text, float maxWidth, float size, bool bold = false)
    {
        if (Width(text, size, bold) <= maxWidth) return text;
        var cut = text;
        while (cut.Length > 0 && Width(cut + "...", size, bold) > maxWidth) cut = cut[..^1];
        return cut.TrimEnd() + "...";
    }

    /// <summary>The finished file.</summary>
    public byte[] ToBytes(string title)
    {
        using var output = new MemoryStream();
        var offsets = new List<long>();
        void Write(string s) { var b = Encoding.ASCII.GetBytes(s); output.Write(b, 0, b.Length); }
        void Start(int number) { offsets.Add(output.Position); Write($"{number} 0 obj\n"); }

        Write("%PDF-1.4\n");
        output.Write(new byte[] { (byte)'%', 0xE2, 0xE3, 0xCF, 0xD3, (byte)'\n' });

        var pageCount = _pages.Count;
        var firstPage = 6;
        // Pictures follow the pages: each takes one object, plus one for its transparency.
        var imageNumbers = new List<int>();
        var next = firstPage + pageCount * 2;
        foreach (var image in _images)
        {
            imageNumbers.Add(next);
            next += image.Alpha == null ? 1 : 2;
        }

        var xObjects = _images.Count == 0 ? string.Empty
            : " /XObject << " + string.Join(' ', imageNumbers.Select((n, i) => $"/Im{i} {n} 0 R")) + " >>";
        var kids = string.Join(' ', Enumerable.Range(0, pageCount).Select(i => $"{firstPage + i * 2} 0 R"));

        Start(1); Write("<< /Type /Catalog /Pages 2 0 R >>\nendobj\n");
        Start(2); Write($"<< /Type /Pages /Kids [{kids}] /Count {pageCount} >>\nendobj\n");
        Start(3); Write("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica /Encoding /WinAnsiEncoding >>\nendobj\n");
        Start(4); Write("<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold /Encoding /WinAnsiEncoding >>\nendobj\n");
        Start(5); Write("<< /Title "); output.Write(Encode(Literal(title))); Write(" /Producer (Workora) >>\nendobj\n");

        for (var i = 0; i < pageCount; i++)
        {
            var pageNumber = firstPage + i * 2;
            Start(pageNumber);
            Write($"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 {N(PageWidth)} {N(PageHeight)}] " +
                  $"/Resources << /Font << /F1 3 0 R /F2 4 0 R >>{xObjects} >> /Contents {pageNumber + 1} 0 R >>\nendobj\n");

            var content = Compress(Encode(_pages[i].ToString()));
            Start(pageNumber + 1);
            Write($"<< /Length {content.Length} /Filter /FlateDecode >>\nstream\n");
            output.Write(content);
            Write("\nendstream\nendobj\n");
        }

        for (var i = 0; i < _images.Count; i++)
        {
            var image = _images[i];
            var number = imageNumbers[i];
            var mask = image.Alpha == null ? string.Empty : $" /SMask {number + 1} 0 R";
            Start(number);
            Write($"<< /Type /XObject /Subtype /Image /Width {image.Width} /Height {image.Height} /ColorSpace {image.ColorSpace} " +
                  $"/BitsPerComponent 8 /Filter {image.Filter}{mask} /Length {image.Data.Length} >>\nstream\n");
            output.Write(image.Data);
            Write("\nendstream\nendobj\n");
            if (image.Alpha == null) continue;
            Start(number + 1);
            Write($"<< /Type /XObject /Subtype /Image /Width {image.Width} /Height {image.Height} /ColorSpace /DeviceGray " +
                  $"/BitsPerComponent 8 /Filter /FlateDecode /Length {image.Alpha.Length} >>\nstream\n");
            output.Write(image.Alpha);
            Write("\nendstream\nendobj\n");
        }

        var xref = output.Position;
        Write($"xref\n0 {offsets.Count + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) Write($"{offset:D10} 00000 n \n");
        Write($"trailer\n<< /Size {offsets.Count + 1} /Root 1 0 R /Info 5 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return output.ToArray();
    }

    /// <summary>A PDF string literal: brackets and backslashes escaped, anything else outside ASCII written as an octal byte.</summary>
    public static string Literal(string text)
    {
        var s = new StringBuilder("(");
        foreach (var c in Plain(text))
        {
            var b = ToByte(c);
            switch (b)
            {
                case (byte)'(' or (byte)')' or (byte)'\\':
                    s.Append('\\').Append((char)b);
                    break;
                case < 32 or > 126:
                    s.Append('\\').Append(Convert.ToString(b, 8).PadLeft(3, '0'));
                    break;
                default:
                    s.Append((char)b);
                    break;
            }
        }

        return s.Append(')').ToString();
    }

    // The standard fonts have no rupee sign.
    private static string Plain(string text) => text.Replace("₹ ", "₹").Replace("₹", "Rs. ");

    private static byte ToByte(char c) => c switch
    {
        '\t' or '\r' or '\n' => (byte)' ',
        < ' ' => (byte)' ',
        <= '~' => (byte)c,
        >= ' ' and <= 'ÿ' => (byte)c,
        _ => Cp1252.TryGetValue(c, out var b) ? b : (byte)'?',
    };

    private static byte[] Encode(string ascii) => Encoding.ASCII.GetBytes(ascii);

    private static byte[] Compress(byte[] data)
    {
        using var buffer = new MemoryStream();
        using (var zlib = new ZLibStream(buffer, CompressionLevel.Optimal, leaveOpen: true)) zlib.Write(data, 0, data.Length);
        return buffer.ToArray();
    }

    private static string N(float value) => Math.Round(value, 2).ToString("0.##", Invariant);
}
