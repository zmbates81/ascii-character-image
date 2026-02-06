using AsciiRender.Core;

namespace AsciiRender.Tests;

/// <summary>
/// Static helper methods for creating synthetic <see cref="ImageData"/> instances
/// used across the test suite. All images use fully opaque (alpha = 255) pixels.
/// </summary>
public static class TestImageHelper
{
    /// <summary>
    /// Creates an image where every pixel has the same RGBA colour.
    /// </summary>
    /// <param name="width">Image width in pixels.</param>
    /// <param name="height">Image height in pixels.</param>
    /// <param name="r">Red channel value.</param>
    /// <param name="g">Green channel value.</param>
    /// <param name="b">Blue channel value.</param>
    /// <returns>A uniform-colour <see cref="ImageData"/>.</returns>
    public static ImageData CreateSolidImage(int width, int height, byte r, byte g, byte b)
    {
        var pixels = new byte[width * height * ImageData.BytesPerPixel];

        for (int i = 0; i < width * height; i++)
        {
            int offset = i * ImageData.BytesPerPixel;
            pixels[offset] = r;
            pixels[offset + 1] = g;
            pixels[offset + 2] = b;
            pixels[offset + 3] = 255; // fully opaque
        }

        return new ImageData(width, height, pixels);
    }

    /// <summary>
    /// Creates a horizontal gradient image that transitions from pure black on the
    /// left edge to pure white on the right edge. Each row is identical.
    /// </summary>
    /// <param name="width">Image width in pixels. Must be at least 2.</param>
    /// <param name="height">Image height in pixels.</param>
    /// <returns>A horizontally-graded <see cref="ImageData"/>.</returns>
    public static ImageData CreateGradientImage(int width, int height)
    {
        var pixels = new byte[width * height * ImageData.BytesPerPixel];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                byte val = width > 1
                    ? (byte)(x * 255 / (width - 1))
                    : (byte)128;

                int offset = (y * width + x) * ImageData.BytesPerPixel;
                pixels[offset] = val;
                pixels[offset + 1] = val;
                pixels[offset + 2] = val;
                pixels[offset + 3] = 255;
            }
        }

        return new ImageData(width, height, pixels);
    }

    /// <summary>
    /// Creates a checkerboard image with alternating black and white square cells.
    /// The top-left cell is black.
    /// </summary>
    /// <param name="width">Image width in pixels.</param>
    /// <param name="height">Image height in pixels.</param>
    /// <param name="cellSize">The side length of each checkerboard cell in pixels.</param>
    /// <returns>A checkerboard <see cref="ImageData"/>.</returns>
    public static ImageData CreateCheckerboard(int width, int height, int cellSize)
    {
        var pixels = new byte[width * height * ImageData.BytesPerPixel];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                bool isWhite = ((x / cellSize) + (y / cellSize)) % 2 == 1;
                byte val = isWhite ? (byte)255 : (byte)0;

                int offset = (y * width + x) * ImageData.BytesPerPixel;
                pixels[offset] = val;
                pixels[offset + 1] = val;
                pixels[offset + 2] = val;
                pixels[offset + 3] = 255;
            }
        }

        return new ImageData(width, height, pixels);
    }

    /// <summary>
    /// Creates a vertical gradient image that transitions from pure black at the top
    /// to pure white at the bottom. Each column is identical.
    /// </summary>
    /// <param name="width">Image width in pixels.</param>
    /// <param name="height">Image height in pixels. Must be at least 2.</param>
    /// <returns>A vertically-graded <see cref="ImageData"/>.</returns>
    public static ImageData CreateVerticalGradient(int width, int height)
    {
        var pixels = new byte[width * height * ImageData.BytesPerPixel];

        for (int y = 0; y < height; y++)
        {
            byte val = height > 1
                ? (byte)(y * 255 / (height - 1))
                : (byte)128;

            for (int x = 0; x < width; x++)
            {
                int offset = (y * width + x) * ImageData.BytesPerPixel;
                pixels[offset] = val;
                pixels[offset + 1] = val;
                pixels[offset + 2] = val;
                pixels[offset + 3] = 255;
            }
        }

        return new ImageData(width, height, pixels);
    }
}
