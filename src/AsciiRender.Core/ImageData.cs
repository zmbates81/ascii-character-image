namespace AsciiRender.Core;

/// <summary>
/// Represents raw, decoded image pixel data in RGBA format.
/// Each pixel occupies 4 consecutive bytes in the <see cref="Pixels"/> array
/// in the order: Red, Green, Blue, Alpha.
/// </summary>
public class ImageData
{
    /// <summary>
    /// The width of the image in pixels.
    /// </summary>
    public int Width { get; }

    /// <summary>
    /// The height of the image in pixels.
    /// </summary>
    public int Height { get; }

    /// <summary>
    /// The raw pixel buffer in RGBA format. The length of this array is
    /// <c>Width * Height * 4</c>. Pixels are stored in row-major order,
    /// starting from the top-left corner.
    /// </summary>
    public byte[] Pixels { get; }

    /// <summary>
    /// The number of bytes per pixel (always 4 for RGBA).
    /// </summary>
    public const int BytesPerPixel = 4;

    /// <summary>
    /// Initializes a new <see cref="ImageData"/> instance.
    /// </summary>
    /// <param name="width">Image width in pixels. Must be greater than zero.</param>
    /// <param name="height">Image height in pixels. Must be greater than zero.</param>
    /// <param name="pixels">
    /// Raw RGBA pixel buffer. Must have exactly <c>width * height * 4</c> elements.
    /// </param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="width"/> or <paramref name="height"/> is less than 1.
    /// </exception>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="pixels"/> is <c>null</c>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when the length of <paramref name="pixels"/> does not match the expected size.
    /// </exception>
    public ImageData(int width, int height, byte[] pixels)
    {
        if (width < 1)
            throw new ArgumentOutOfRangeException(nameof(width), width,
                "Image width must be at least 1.");
        if (height < 1)
            throw new ArgumentOutOfRangeException(nameof(height), height,
                "Image height must be at least 1.");

        ArgumentNullException.ThrowIfNull(pixels);

        int expectedLength = width * height * BytesPerPixel;
        if (pixels.Length != expectedLength)
            throw new ArgumentException(
                $"Pixel buffer length {pixels.Length} does not match expected length " +
                $"{expectedLength} for a {width}x{height} RGBA image.",
                nameof(pixels));

        Width = width;
        Height = height;
        Pixels = pixels;
    }

    /// <summary>
    /// Retrieves the RGBA components of the pixel at the specified coordinates.
    /// </summary>
    /// <param name="x">The zero-based horizontal coordinate (column).</param>
    /// <param name="y">The zero-based vertical coordinate (row).</param>
    /// <returns>A tuple containing the Red, Green, Blue, and Alpha byte values.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="x"/> or <paramref name="y"/> is outside the image bounds.
    /// </exception>
    public (byte R, byte G, byte B, byte A) GetPixel(int x, int y)
    {
        if (x < 0 || x >= Width)
            throw new ArgumentOutOfRangeException(nameof(x), x,
                $"X coordinate must be in the range [0, {Width - 1}].");
        if (y < 0 || y >= Height)
            throw new ArgumentOutOfRangeException(nameof(y), y,
                $"Y coordinate must be in the range [0, {Height - 1}].");

        int offset = (y * Width + x) * BytesPerPixel;
        return (Pixels[offset], Pixels[offset + 1], Pixels[offset + 2], Pixels[offset + 3]);
    }

    /// <summary>
    /// Computes the perceived luminance of the pixel at the specified coordinates
    /// using the standard Rec. 601 luma coefficients: L = 0.299R + 0.587G + 0.114B.
    /// The result is normalized to the range [0.0, 1.0].
    /// </summary>
    /// <param name="x">The zero-based horizontal coordinate (column).</param>
    /// <param name="y">The zero-based vertical coordinate (row).</param>
    /// <returns>A luminance value in [0.0, 1.0].</returns>
    public double GetLuminance(int x, int y)
    {
        var (r, g, b, _) = GetPixel(x, y);
        return (0.299 * r + 0.587 * g + 0.114 * b) / 255.0;
    }
}
