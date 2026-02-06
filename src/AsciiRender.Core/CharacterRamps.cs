using System.Collections.ObjectModel;

namespace AsciiRender.Core;

/// <summary>
/// Provides built-in character ramp presets for ASCII art rendering.
/// A character ramp is a string of characters ordered from darkest (lowest luminance)
/// to brightest (highest luminance). The renderer maps each cell's average brightness
/// to one of these characters.
/// </summary>
public static class CharacterRamps
{
    /// <summary>
    /// A 10-character general-purpose ramp suitable for most images.
    /// Characters: <c>" .:-=+*#%@"</c>
    /// </summary>
    public const string Standard = " .:-=+*#%@";

    /// <summary>
    /// A 70-character high-fidelity ramp that produces smoother gradients at the cost
    /// of requiring more distinct characters to be legible.
    /// </summary>
    public const string Detailed =
        " .'`^\",:;Il!i><~+_-?][}{1)(|/tfjrxnuvczXYUJCLQ0OZmwqpdbkhao*#MW&8%B@$";

    /// <summary>
    /// A 5-character ramp using Unicode block-drawing characters for a blocky,
    /// pixel-art aesthetic. Requires a font that supports these characters.
    /// Characters: <c>" \u2591\u2592\u2593\u2588"</c>
    /// </summary>
    public const string Blocks = " \u2591\u2592\u2593\u2588";

    /// <summary>
    /// A minimal 5-character ramp for low-resolution or thumbnail output.
    /// Characters: <c>" .oO@"</c>
    /// </summary>
    public const string Simple = " .oO@";

    /// <summary>
    /// The name used to identify the <see cref="Standard"/> ramp in the presets dictionary.
    /// </summary>
    public const string StandardName = "Standard";

    /// <summary>
    /// The name used to identify the <see cref="Detailed"/> ramp in the presets dictionary.
    /// </summary>
    public const string DetailedName = "Detailed";

    /// <summary>
    /// The name used to identify the <see cref="Blocks"/> ramp in the presets dictionary.
    /// </summary>
    public const string BlocksName = "Blocks";

    /// <summary>
    /// The name used to identify the <see cref="Simple"/> ramp in the presets dictionary.
    /// </summary>
    public const string SimpleName = "Simple";

    private static readonly ReadOnlyDictionary<string, string> PresetsDictionary =
        new(new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { StandardName, Standard },
            { DetailedName, Detailed },
            { BlocksName, Blocks },
            { SimpleName, Simple }
        });

    /// <summary>
    /// Returns all built-in character ramp presets as a read-only dictionary
    /// keyed by preset name (case-insensitive).
    /// </summary>
    /// <returns>
    /// A read-only dictionary mapping preset names (e.g., "Standard", "Detailed")
    /// to their character ramp strings.
    /// </returns>
    public static IReadOnlyDictionary<string, string> GetAllPresets() => PresetsDictionary;

    /// <summary>
    /// Attempts to retrieve a preset ramp by name (case-insensitive).
    /// </summary>
    /// <param name="name">The preset name to look up.</param>
    /// <param name="ramp">
    /// When this method returns <c>true</c>, contains the character ramp string;
    /// otherwise, <c>null</c>.
    /// </param>
    /// <returns><c>true</c> if the preset was found; otherwise, <c>false</c>.</returns>
    public static bool TryGetPreset(string name, out string? ramp)
    {
        if (name is null)
        {
            ramp = null;
            return false;
        }

        return PresetsDictionary.TryGetValue(name, out ramp);
    }
}
