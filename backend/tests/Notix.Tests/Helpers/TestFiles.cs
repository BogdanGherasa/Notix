using System.Text;
using Microsoft.AspNetCore.Http;
using SkiaSharp;

namespace Notix.Tests.Helpers;

public static class TestFiles
{
    public static IFormFile ToFormFile(byte[] content, string fileName)
    {
        MemoryStream stream = new MemoryStream(content);
        return new FormFile(stream, 0, content.Length, "file", fileName);
    }

    public static byte[] CreatePdf(int pageCount, bool withJavaScript)
    {
        List<string> objects = new List<string>();

        string catalog = withJavaScript
            ? "<< /Type /Catalog /Pages 2 0 R /OpenAction 3 0 R >>"
            : "<< /Type /Catalog /Pages 2 0 R >>";
        objects.Add(catalog);

        int firstPageNumber = withJavaScript ? 4 : 3;
        StringBuilder kids = new StringBuilder();
        for (int i = 0; i < pageCount; i++)
        {
            kids.Append(firstPageNumber + i).Append(" 0 R ");
        }

        objects.Add("<< /Type /Pages /Kids [" + kids.ToString().Trim() + "] /Count " + pageCount + " >>");

        if (withJavaScript)
        {
            objects.Add("<< /S /JavaScript /JS (app.alert('hello')) >>");
        }

        for (int i = 0; i < pageCount; i++)
        {
            objects.Add("<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] >>");
        }

        StringBuilder pdf = new StringBuilder("%PDF-1.4\n");
        List<int> offsets = new List<int>();
        for (int i = 0; i < objects.Count; i++)
        {
            offsets.Add(pdf.Length);
            pdf.Append(i + 1).Append(" 0 obj\n").Append(objects[i]).Append("\nendobj\n");
        }

        int xrefOffset = pdf.Length;
        pdf.Append("xref\n0 ").Append(objects.Count + 1).Append('\n');
        pdf.Append("0000000000 65535 f \n");
        foreach (int offset in offsets)
        {
            pdf.Append(offset.ToString("D10")).Append(" 00000 n \n");
        }

        pdf.Append("trailer\n<< /Size ").Append(objects.Count + 1).Append(" /Root 1 0 R >>\n");
        pdf.Append("startxref\n").Append(xrefOffset).Append("\n%%EOF\n");

        return Encoding.ASCII.GetBytes(pdf.ToString());
    }

    public static byte[] CreateJpeg(int width, int height)
    {
        using SKBitmap bitmap = new SKBitmap(width, height);
        using SKCanvas canvas = new SKCanvas(bitmap);
        canvas.Clear(new SKColor(47, 91, 234));

        using SKImage image = SKImage.FromBitmap(bitmap);
        using SKData data = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return data.ToArray();
    }

    public static byte[] CreateJpegWithExif(string hiddenText)
    {
        byte[] jpeg = CreateJpeg(400, 300);

        List<byte> exif = new List<byte>();
        exif.AddRange(Encoding.ASCII.GetBytes("Exif\0\0"));
        exif.AddRange(new byte[] { 0x49, 0x49, 0x2A, 0x00, 0x08, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 });
        exif.AddRange(Encoding.ASCII.GetBytes(hiddenText));

        int segmentLength = exif.Count + 2;
        List<byte> result = new List<byte>();
        result.Add(jpeg[0]);
        result.Add(jpeg[1]);
        result.Add(0xFF);
        result.Add(0xE1);
        result.Add((byte)(segmentLength >> 8));
        result.Add((byte)(segmentLength & 0xFF));
        result.AddRange(exif);

        for (int i = 2; i < jpeg.Length; i++)
        {
            result.Add(jpeg[i]);
        }

        return result.ToArray();
    }

    public static bool ContainsSequence(byte[] content, byte[] sequence)
    {
        for (int start = 0; start <= content.Length - sequence.Length; start++)
        {
            bool matches = true;
            for (int i = 0; i < sequence.Length; i++)
            {
                if (content[start + i] != sequence[i])
                {
                    matches = false;
                    break;
                }
            }

            if (matches)
            {
                return true;
            }
        }

        return false;
    }
}
