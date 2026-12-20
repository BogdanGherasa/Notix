using Notix.Api.Exceptions.Common;
using SkiaSharp;

namespace Notix.Api.Security.FileValidation;

public class ImageFileValidator : FileValidatorBase
{
    private const int MinSize = 200;
    private const int MaxSize = 8000;
    private const int MaxOutputWidth = 1600;
    private const int JpegQuality = 85;

    private static readonly byte[] JpegSignature = { 0xFF, 0xD8, 0xFF };
    private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

    protected override Dictionary<string, byte[]> SignaturesByExtension { get; } = new Dictionary<string, byte[]>
    {
        [".jpg"] = JpegSignature,
        [".jpeg"] = JpegSignature,
        [".png"] = PngSignature
    };

    protected override Task<ValidatedFile> InspectContentAsync(byte[] content, string extension, string fileName)
    {
        using SKData data = SKData.CreateCopy(content);
        using SKCodec? codec = SKCodec.Create(data);
        if (codec == null)
        {
            throw Rejected("The file " + fileName + " could not be read as an image.");
        }

        int width = codec.Info.Width;
        int height = codec.Info.Height;
        if (width < MinSize || height < MinSize || width > MaxSize || height > MaxSize)
        {
            throw Rejected("The image " + fileName + " must be between 200x200 and 8000x8000 pixels.");
        }

        using SKBitmap? decoded = SKBitmap.Decode(codec);
        if (decoded == null)
        {
            throw Rejected("The file " + fileName + " could not be read as an image.");
        }

        using SKBitmap oriented = ApplyOrientation(decoded, codec.EncodedOrigin);
        byte[] jpeg = RedrawAsJpeg(oriented);

        ValidatedFile result = new ValidatedFile(jpeg, ".jpg", PageCount: null);
        return Task.FromResult(result);
    }

    private static SKBitmap ApplyOrientation(SKBitmap source, SKEncodedOrigin origin)
    {
        int degrees = 0;
        if (origin == SKEncodedOrigin.BottomRight)
        {
            degrees = 180;
        }
        else if (origin == SKEncodedOrigin.RightTop)
        {
            degrees = 90;
        }
        else if (origin == SKEncodedOrigin.LeftBottom)
        {
            degrees = 270;
        }

        if (degrees == 0)
        {
            return source.Copy();
        }

        bool swapSides = degrees == 90 || degrees == 270;
        int newWidth = swapSides ? source.Height : source.Width;
        int newHeight = swapSides ? source.Width : source.Height;

        SKBitmap rotated = new SKBitmap(newWidth, newHeight);
        using SKCanvas canvas = new SKCanvas(rotated);
        canvas.Translate(newWidth / 2f, newHeight / 2f);
        canvas.RotateDegrees(degrees);
        canvas.Translate(-source.Width / 2f, -source.Height / 2f);
        canvas.DrawBitmap(source, 0, 0, new SKSamplingOptions(SKFilterMode.Linear));

        return rotated;
    }

    private static byte[] RedrawAsJpeg(SKBitmap source)
    {
        int targetWidth = source.Width;
        int targetHeight = source.Height;
        if (targetWidth > MaxOutputWidth)
        {
            targetHeight = (int)Math.Round(source.Height * (MaxOutputWidth / (double)source.Width));
            targetWidth = MaxOutputWidth;
        }

        SKImageInfo info = new SKImageInfo(targetWidth, targetHeight, SKColorType.Rgba8888, SKAlphaType.Premul);
        using SKSurface surface = SKSurface.Create(info);
        SKCanvas canvas = surface.Canvas;
        canvas.Clear(SKColors.White);

        using SKImage sourceImage = SKImage.FromBitmap(source);
        SKRect destination = new SKRect(0, 0, targetWidth, targetHeight);
        canvas.DrawImage(sourceImage, destination, new SKSamplingOptions(SKCubicResampler.Mitchell));

        using SKImage finalImage = surface.Snapshot();
        using SKData encoded = finalImage.Encode(SKEncodedImageFormat.Jpeg, JpegQuality);
        return encoded.ToArray();
    }

    private static FileRejectedException Rejected(string message)
    {
        return new FileRejectedException(StatusCodes.Status400BadRequest, message);
    }
}
