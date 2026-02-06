using System.Text.Json.Serialization;

namespace AsciiRender.Core;

/// <summary>
/// Configuration settings that control how an image is rendered to ASCII art.
/// </summary>
public class RenderConfig
{
    /// <summary>
    /// The number of character columns in the output. Controls the horizontal resolution
    /// of the rendered ASCII art. Higher values produce more detailed output.
    /// </summary>
    [JsonPropertyName("outputColumns")]
    public int OutputColumns { get; set; } = 80;

    /// <summary>
    /// Correction factor for the aspect ratio of monospaced characters.
    /// Typical terminal characters are approximately twice as tall as they are wide,
    /// so the default value of 0.5 compensates for this by sampling fewer pixel rows
    /// per cell than columns, keeping the output visually proportional.
    /// </summary>
    [JsonPropertyName("aspectRatioCorrection")]
    public double AspectRatioCorrection { get; set; } = 0.5;

    /// <summary>
    /// The string of characters used as the brightness ramp, ordered from darkest (lowest
    /// luminance) to brightest (highest luminance). Each character represents a discrete
    /// brightness level in the output.
    /// </summary>
    [JsonPropertyName("characterRamp")]
    public string CharacterRamp { get; set; } = CharacterRamps.Standard;

    /// <summary>
    /// When <c>true</c>, the brightness mapping is inverted so that bright pixels map to
    /// dark characters and vice versa. Useful when rendering on a dark terminal background.
    /// </summary>
    [JsonPropertyName("invertBrightness")]
    public bool InvertBrightness { get; set; } = false;

    /// <summary>
    /// Creates a deep copy of this configuration instance.
    /// </summary>
    /// <returns>A new <see cref="RenderConfig"/> with identical settings.</returns>
    public RenderConfig Clone() => new()
    {
        OutputColumns = OutputColumns,
        AspectRatioCorrection = AspectRatioCorrection,
        CharacterRamp = CharacterRamp,
        InvertBrightness = InvertBrightness
    };

    /// <summary>
    /// Validates the configuration and throws <see cref="ArgumentException"/> if any
    /// values are out of acceptable range.
    /// </summary>
    /// <exception cref="ArgumentException">Thrown when a configuration value is invalid.</exception>
    public void Validate()
    {
        if (OutputColumns < 1)
            throw new ArgumentException(
                $"{nameof(OutputColumns)} must be at least 1, but was {OutputColumns}.");

        if (AspectRatioCorrection <= 0.0)
            throw new ArgumentException(
                $"{nameof(AspectRatioCorrection)} must be positive, but was {AspectRatioCorrection}.");

        if (string.IsNullOrEmpty(CharacterRamp))
            throw new ArgumentException(
                $"{nameof(CharacterRamp)} must not be null or empty.");
    }
}
