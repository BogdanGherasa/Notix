using System.Text;
using Notix.Api.Exceptions.Common;
using UglyToad.PdfPig;

namespace Notix.Api.Security.FileValidation;

public class PdfFileValidator : FileValidatorBase
{
    private const int MaxBytesAfterEndOfFile = 1024;
    private const string EndOfFileMarker = "%%EOF";

    private static readonly byte[] PdfSignature = { 0x25, 0x50, 0x44, 0x46, 0x2D };

    private static readonly string[] ForbiddenKeywords =
    {
        "/JavaScript", "/JS", "/OpenAction", "/AA", "/Launch",
        "/EmbeddedFile", "/EmbeddedFiles", "/RichMedia", "/XFA", "/SubmitForm", "/ImportData"
    };

    protected override Dictionary<string, byte[]> SignaturesByExtension { get; } = new Dictionary<string, byte[]>
    {
        [".pdf"] = PdfSignature
    };

    protected override Task<ValidatedFile> InspectContentAsync(byte[] content, string extension, string fileName)
    {
        string text = Encoding.Latin1.GetString(content);

        foreach (string keyword in ForbiddenKeywords)
        {
            if (ContainsPdfName(text, keyword))
            {
                throw Rejected("The PDF " + fileName + " contains scripts, attachments or hidden actions.");
            }
        }

        int endOfFileIndex = text.LastIndexOf(EndOfFileMarker, StringComparison.Ordinal);
        if (endOfFileIndex < 0)
        {
            throw Rejected("The PDF " + fileName + " is not a complete PDF document.");
        }

        int bytesAfterEndOfFile = text.Length - (endOfFileIndex + EndOfFileMarker.Length);
        if (bytesAfterEndOfFile > MaxBytesAfterEndOfFile)
        {
            throw Rejected("The PDF " + fileName + " contains hidden data after the end of the document.");
        }

        int pageCount = CountPages(content, fileName);

        ValidatedFile result = new ValidatedFile(content, extension, pageCount);
        return Task.FromResult(result);
    }

    private static bool ContainsPdfName(string text, string name)
    {
        int index = text.IndexOf(name, StringComparison.Ordinal);
        while (index >= 0)
        {
            int nextIndex = index + name.Length;
            if (nextIndex >= text.Length || IsPdfNameEnd(text[nextIndex]))
            {
                return true;
            }

            index = text.IndexOf(name, nextIndex, StringComparison.Ordinal);
        }

        return false;
    }

    private static bool IsPdfNameEnd(char character)
    {
        return char.IsWhiteSpace(character) || "/()<>[]{}%".Contains(character);
    }

    private static int CountPages(byte[] content, string fileName)
    {
        int pageCount;
        try
        {
            using PdfDocument document = PdfDocument.Open(content);
            pageCount = document.NumberOfPages;
        }
        catch (Exception)
        {
            throw Rejected("The file " + fileName + " could not be read as a PDF document.");
        }

        if (pageCount == 0)
        {
            throw Rejected("The PDF " + fileName + " has no pages.");
        }

        return pageCount;
    }

    private static FileRejectedException Rejected(string message)
    {
        return new FileRejectedException(StatusCodes.Status400BadRequest, message);
    }
}
