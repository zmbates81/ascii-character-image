using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using AsciiRender.Core;

namespace AsciiRender.App.Services;

/// <summary>
/// WPF-based implementation of <see cref="IImageLoader"/> that uses WPF's built-in
/// <see cref="BitmapImage"/> and <see cref="FormatConvertedBitmap"/> classes to decode
/// image files (PNG, JPEG, BMP, GIF, TIFF, etc.) into raw RGBA pixel buffers.
/// </summary>
public class WpfImageLoader : IImageLoader
{
    /// <summary>
    /// Decodes the specified encoded image bytes into an <see cref="ImageData"/> instance
    /// containing raw RGBA pixel data.
    /// </summary>
    /// <param name="data">The encoded image data (e.g., the contents of a PNG or JPEG file).</param>
    /// <returns>An <see cref="ImageData"/> containing the decoded RGBA pixels.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="data"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the image format is unsupported or the data is corrupt.
    /// </exception>
    public ImageData LoadImage(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);

        using var stream = new MemoryStream(data);
        return LoadImage(stream);
    }

    /// <summary>
    /// Decodes image data from the specified stream into an <see cref="ImageData"/>
    /// instance containing raw RGBA pixel data.
    /// </summary>
    /// <param name="stream">A readable stream containing encoded image data.</param>
    /// <returns>An <see cref="ImageData"/> containing the decoded RGBA pixels.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream"/> is null.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the image format is unsupported or the data is corrupt.
    /// </exception>
    public ImageData LoadImage(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);

        try
        {
            var bitmapImage = new BitmapImage();
            bitmapImage.BeginInit();
            bitmapImage.CacheOption = BitmapCacheOption.OnLoad;
            bitmapImage.StreamSource = stream;
            bitmapImage.EndInit();
            bitmapImage.Freeze();

            return ConvertToImageData(bitmapImage);
        }
        catch (Exception ex) when (ex is not ArgumentNullException and not InvalidOperationException)
        {
            throw new InvalidOperationException(
                $"Failed to decode image data: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Converts a WPF <see cref="BitmapSource"/> to the core <see cref="ImageData"/> format
    /// by extracting RGBA pixel data. If the source is not already in Bgra32 format, it is
    /// converted first.
    /// </summary>
    /// <param name="source">The bitmap source to convert.</param>
    /// <returns>An <see cref="ImageData"/> containing the RGBA pixel buffer.</returns>
    private static ImageData ConvertToImageData(BitmapSource source)
    {
        // Ensure the bitmap is in Bgra32 format for consistent pixel access
        BitmapSource convertedSource;
        if (source.Format != PixelFormats.Bgra32)
        {
            convertedSource = new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0);
            if (convertedSource is Freezable freezable)
                freezable.Freeze();
        }
        else
        {
            convertedSource = source;
        }

        int width = convertedSource.PixelWidth;
        int height = convertedSource.PixelHeight;
        int stride = width * 4; // 4 bytes per pixel (BGRA)
        var bgraPixels = new byte[height * stride];

        convertedSource.CopyPixels(bgraPixels, stride, 0);

        // Convert from BGRA to RGBA format
        var rgbaPixels = new byte[bgraPixels.Length];
        for (int i = 0; i < bgraPixels.Length; i += 4)
        {
            rgbaPixels[i] = bgraPixels[i + 2];     // R (from B position)
            rgbaPixels[i + 1] = bgraPixels[i + 1]; // G (stays)
            rgbaPixels[i + 2] = bgraPixels[i];     // B (from R position)
            rgbaPixels[i + 3] = bgraPixels[i + 3]; // A (stays)
        }

        return new ImageData(width, height, rgbaPixels);
    }
}
