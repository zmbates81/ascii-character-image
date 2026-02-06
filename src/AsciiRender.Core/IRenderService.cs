namespace AsciiRender.Core;

/// <summary>
/// Service interface for converting images into ASCII art. Provides overloads that
/// accept encoded image data (delegating to an <see cref="IImageLoader"/> for decoding)
/// as well as pre-decoded <see cref="ImageData"/>.
/// </summary>
public interface IRenderService
{
    /// <summary>
    /// Renders encoded image data (PNG, JPEG, BMP, etc.) to ASCII art.
    /// </summary>
    /// <param name="imageData">The encoded image bytes.</param>
    /// <param name="config">The rendering configuration.</param>
    /// <returns>A <see cref="RenderResult"/> containing the ASCII output and diagnostics.</returns>
    RenderResult Render(byte[] imageData, RenderConfig config);

    /// <summary>
    /// Renders an image from a stream to ASCII art.
    /// </summary>
    /// <param name="imageStream">A readable stream containing encoded image data.</param>
    /// <param name="config">The rendering configuration.</param>
    /// <returns>A <see cref="RenderResult"/> containing the ASCII output and diagnostics.</returns>
    RenderResult Render(Stream imageStream, RenderConfig config);

    /// <summary>
    /// Renders pre-decoded image pixel data to ASCII art. This overload bypasses the
    /// <see cref="IImageLoader"/> and operates directly on raw RGBA pixels, making it
    /// ideal for unit testing and scenarios where the caller has already decoded the image.
    /// </summary>
    /// <param name="image">The decoded image pixel data.</param>
    /// <param name="config">The rendering configuration.</param>
    /// <returns>A <see cref="RenderResult"/> containing the ASCII output and diagnostics.</returns>
    RenderResult Render(ImageData image, RenderConfig config);
}
