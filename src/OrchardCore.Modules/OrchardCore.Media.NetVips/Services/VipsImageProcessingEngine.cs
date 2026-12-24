#nullable enable

using NetVips;
using OrchardCore.Media.Core.Processing;
using OrchardCore.Media.Processing;

namespace OrchardCore.Media.NetVips.Services;

/// <summary>
/// An <see cref="IImageProcessingEngine"/> backed by libvips through NetVips. Registered in place of
/// the default ImageSharp engine when the <c>OrchardCore.Media.NetVips</c> feature is enabled.
/// </summary>
internal sealed class VipsImageProcessingEngine : IImageProcessingEngine
{
    // Used as an "unbounded" axis when only one dimension is constrained. Media dimensions
    // are bounded well below this by MediaOptions, so it never clamps a real request.
    private const int UnboundedDimension = 1_000_000;

    public Task<ImageProcessingResult> ProcessAsync(
        Stream input,
        ImageProcessingCommands commands,
        CancellationToken cancellationToken = default)
    {
        var buffer = ReadAllBytes(input);

        // NetVips operations are synchronous native calls — offload to the thread pool.
        return Task.Run(() => Process(buffer, commands), cancellationToken);
    }

    private static ImageProcessingResult Process(byte[] buffer, ImageProcessingCommands commands)
    {
        var width = commands.Width ?? 0;
        var height = commands.Height ?? 0;
        var autoOrient = commands.AutoOrient;

        var (formatString, contentType) = ResolveFormat(commands);

        // Dispose the resized image even if WriteToBuffer throws, to release native memory.
        using var resized = Resize(buffer, commands, width, height, autoOrient);
        var outputBytes = resized.WriteToBuffer(formatString);

        return new ImageProcessingResult
        {
            Output = new MemoryStream(outputBytes),
            ContentType = contentType,
        };
    }

    private static Image Resize(byte[] buffer, ImageProcessingCommands commands, int width, int height, bool autoOrient)
    {
        if (width == 0 && height == 0)
        {
            // No resize requested — decode and re-encode (for example a format-only conversion).
            // There is no size reduction to gain from shrink-on-load, but when orientation is not
            // being applied the whole decode -> encode is a single top-to-bottom pass, so sequential
            // access lets the loader stream it instead of buffering the full-resolution bitmap.
            // Auto-orientation can rotate a quarter turn, which needs random access, so keep the
            // default access in that case.
            var access = autoOrient ? Enums.Access.Random : Enums.Access.Sequential;
            using var source = Image.NewFromBuffer(buffer, access: access);
            return autoOrient ? source.Autorot() : source.Copy();
        }

        return commands.ResizeMode switch
        {
            ResizeMode.Stretch => ApplyStretch(buffer, width, height, autoOrient),
            ResizeMode.Crop => ApplyCrop(buffer, width, height, commands.FocalPointX, commands.FocalPointY, autoOrient),
            ResizeMode.Pad => ApplyPad(buffer, width, height, commands.BackgroundColor, autoOrient, boxPad: false),
            ResizeMode.BoxPad => ApplyPad(buffer, width, height, commands.BackgroundColor, autoOrient, boxPad: true),
            ResizeMode.Min => ApplyMax(buffer, width, height, autoOrient),
            _ => ApplyMax(buffer, width, height, autoOrient),
        };
    }

    // Fits the image within the bounding box, preserving aspect ratio and never upscaling.
    // Uses shrink-on-load from the encoded buffer, which is the fast path for downscaling.
    private static Image ApplyMax(byte[] buffer, int width, int height, bool autoOrient)
    {
        return Image.ThumbnailBuffer(
            buffer,
            width > 0 ? width : UnboundedDimension,
            height: height > 0 ? height : UnboundedDimension,
            size: Enums.Size.Down,
            noRotate: !autoOrient,
            crop: Enums.Interesting.None);
    }

    private static Image ApplyStretch(byte[] buffer, int width, int height, bool autoOrient)
    {
        var targetWidth = width;
        var targetHeight = height;

        // A single missing axis means "leave that axis unchanged". Fill it from the (oriented)
        // source size — read cheaply from the header — so the resample can still happen through
        // shrink-on-load instead of a full-resolution decode.
        if (width == 0 || height == 0)
        {
            var (sourceWidth, sourceHeight) = GetOrientedSize(buffer, autoOrient);
            targetWidth = width > 0 ? width : sourceWidth;
            targetHeight = height > 0 ? height : sourceHeight;
        }

        // Force resampling to the exact dimensions, ignoring aspect ratio.
        return Image.ThumbnailBuffer(
            buffer,
            targetWidth,
            height: targetHeight,
            size: Enums.Size.Force,
            noRotate: !autoOrient,
            crop: Enums.Interesting.None);
    }

    private static Image ApplyCrop(byte[] buffer, int width, int height, float? focalX, float? focalY, bool autoOrient)
    {
        // Fast path: both dimensions known and a centered crop — let libvips cover-and-crop
        // during shrink-on-load.
        if (width > 0 && height > 0 && focalX is null && focalY is null)
        {
            return Image.ThumbnailBuffer(
                buffer,
                width,
                height: height,
                size: Enums.Size.Down,
                noRotate: !autoOrient,
                crop: Enums.Interesting.Centre);
        }

        // Focal-point (or single-axis) crop: scale to cover, then extract. The cover scale is
        // computed from the (oriented) source size read cheaply from the header, so the scaling
        // happens through shrink-on-load rather than a full-resolution decode.
        var (sourceWidth, sourceHeight) = GetOrientedSize(buffer, autoOrient);

        var targetWidth = width > 0 ? width : sourceWidth;
        var targetHeight = height > 0 ? height : sourceHeight;

        // Scale to cover: the larger axis ratio determines the scale.
        var scale = Math.Max((double)targetWidth / sourceWidth, (double)targetHeight / sourceHeight);
        var scaledWidth = Math.Max(1, (int)Math.Round(sourceWidth * scale));
        var scaledHeight = Math.Max(1, (int)Math.Round(sourceHeight * scale));

        // Size.Force to the covered dimensions resamples uniformly (both axes share the cover
        // scale) and lets the loader shrink on decode when scaling down.
        using var scaled = Image.ThumbnailBuffer(
            buffer,
            scaledWidth,
            height: scaledHeight,
            size: Enums.Size.Force,
            noRotate: !autoOrient,
            crop: Enums.Interesting.None);

        var cropW = Math.Min(targetWidth, scaled.Width);
        var cropH = Math.Min(targetHeight, scaled.Height);

        var fx = Math.Clamp(focalX ?? 0.5f, 0f, 1f);
        var fy = Math.Clamp(focalY ?? 0.5f, 0f, 1f);
        var left = (int)(fx * scaled.Width - cropW / 2.0);
        var top = (int)(fy * scaled.Height - cropH / 2.0);

        left = Math.Clamp(left, 0, scaled.Width - cropW);
        top = Math.Clamp(top, 0, scaled.Height - cropH);

        return scaled.ExtractArea(left, top, cropW, cropH);
    }

    private static Image ApplyPad(byte[] buffer, int width, int height, string? bgColor, bool autoOrient, bool boxPad)
    {
        // BoxPad keeps the image at its original size when it already fits the box (no upscale
        // beyond fitting); both modes never upscale because shrink-on-load uses Size.Down.
        using var thumb = Image.ThumbnailBuffer(
            buffer,
            width > 0 ? width : UnboundedDimension,
            height: height > 0 ? height : UnboundedDimension,
            size: Enums.Size.Down,
            noRotate: !autoOrient,
            crop: Enums.Interesting.None);

        // Pad expands the canvas to the requested box. BoxPad only expands to fit the (possibly
        // smaller) thumbnail, so the canvas is the larger of the requested box and the thumbnail.
        var canvasWidth = width > 0 ? width : thumb.Width;
        var canvasHeight = height > 0 ? height : thumb.Height;

        if (boxPad)
        {
            canvasWidth = Math.Max(thumb.Width, canvasWidth);
            canvasHeight = Math.Max(thumb.Height, canvasHeight);
        }

        if (canvasWidth == thumb.Width && canvasHeight == thumb.Height)
        {
            return thumb.Copy();
        }

        var background = BuildBackground(bgColor, thumb.Bands);
        var x = (canvasWidth - thumb.Width) / 2;
        var y = (canvasHeight - thumb.Height) / 2;

        return thumb.Embed(x, y, canvasWidth, canvasHeight, extend: Enums.Extend.Background, background: background);
    }

    // Builds a background pixel matching the image's band layout so Embed never fails on
    // grayscale (1), grayscale+alpha (2), RGB (3) or RGBA (4) images.
    private static double[] BuildBackground(string? hex, int bands)
    {
        var (r, g, b, a) = ParseHexColor(hex);

        return bands switch
        {
            1 => [(r + g + b) / 3.0],
            2 => [(r + g + b) / 3.0, a],
            4 => [r, g, b, a],
            _ => [r, g, b],
        };
    }

    private static (int R, int G, int B, int A) ParseHexColor(string? hex)
    {
        if (string.IsNullOrWhiteSpace(hex))
        {
            return (255, 255, 255, 255);
        }

        hex = hex.TrimStart('#');
        if (hex.Length is 3 or 4)
        {
            hex = string.Concat(hex.Select(digit => new string(digit, 2)));
        }

        if (hex.Length is not (6 or 8))
        {
            return (255, 255, 255, 255);
        }

        return (
            Convert.ToInt32(hex[0..2], 16),
            Convert.ToInt32(hex[2..4], 16),
            Convert.ToInt32(hex[4..6], 16),
            hex.Length == 8 ? Convert.ToInt32(hex[6..8], 16) : 255);
    }

    // Reads the source dimensions from the encoded header without decoding the pixels, then
    // accounts for an EXIF orientation that rotates the image a quarter turn (which swaps the
    // logical width and height). Used to derive shrink-on-load targets for the crop and stretch
    // paths so they never need a full-resolution decode.
    private static (int Width, int Height) GetOrientedSize(byte[] buffer, bool autoOrient)
    {
        using var probe = Image.NewFromBuffer(buffer, access: Enums.Access.Sequential);

        var width = probe.Width;
        var height = probe.Height;

        if (autoOrient && Array.IndexOf(probe.GetFields(), "orientation") >= 0)
        {
            // EXIF orientations 5-8 rotate by 90/270 degrees, swapping width and height.
            var orientation = (int)probe.Get("orientation");
            if (orientation is >= 5 and <= 8)
            {
                (width, height) = (height, width);
            }
        }

        return (width, height);
    }

    private static (string FormatString, string ContentType) ResolveFormat(ImageProcessingCommands commands)
    {
        var quality = commands.Quality ?? 0;
        if (quality is <= 0 or > 100)
        {
            quality = 85;
        }

        return commands.Format switch
        {
            Format.Png => (".png", MediaResizingConstants.PngContentType),
            Format.Gif => (".gif", MediaResizingConstants.GifContentType),
            Format.WebP => ($".webp[Q={quality}]", MediaResizingConstants.WebpContentType),
            _ => ($".jpg[Q={quality}]", MediaResizingConstants.JpegContentType),
        };
    }

    private static byte[] ReadAllBytes(Stream stream)
    {
        if (stream is MemoryStream ms)
        {
            return ms.ToArray();
        }

        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return buffer.ToArray();
    }
}
