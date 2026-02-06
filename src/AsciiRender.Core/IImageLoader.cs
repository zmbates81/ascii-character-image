namespace AsciiRender.Core;

/// <summary>
/// Abstraction for decoding encoded image data (PNG, JPEG, BMP, etc.) into raw
/// <see cref="ImageData"/> pixel buffers. Implementations are platform-specific;
/// for example, a WPF application might use <c>BitmapImage</c> while a console
/// application on Linux might use SkiaSharp.
/// </summary>
public interface IImageLoader
{
    /// <summary>
    /// Decodes the specified encoded image bytes into an <see cref="ImageData"/> instance
    /// containing raw RGBA pixel data.
    /// </summary>
    /// <param name="data">
    /// The encoded image data (e.g., the contents of a PNG or JPEG file).
    /// </param>
    /// <returns>An <see cref="ImageData"/> containing the decoded RGBA pixels.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="data"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the image format is unsupported or the data is corrupt.
    /// </exception>
    ImageData LoadImage(byte[] data);

    /// <summary>
    /// Decodes image data from the specified stream into an <see cref="ImageData"/>
    /// instance containing raw RGBA pixel data.
    /// </summary>
    /// <param name="stream">
    /// A readable stream containing encoded image data.
    /// </param>
    /// <returns>An <see cref="ImageData"/> containing the decoded RGBA pixels.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="stream"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the image format is unsupported or the data is corrupt.
    /// </exception>
    ImageData LoadImage(Stream stream);
}
