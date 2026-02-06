using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AsciiRender.App.Services;

/// <summary>
/// Persists and retrieves user settings (output columns, selected ramp, invert brightness,
/// last opened file path) to a JSON file in the user's application data folder.
/// Settings are stored at <c>%APPDATA%/AsciiRender/settings.json</c>.
/// </summary>
public class SettingsService
{
    private static readonly string SettingsDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "AsciiRender");

    private static readonly string SettingsFilePath = Path.Combine(
        SettingsDirectory, "settings.json");

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    /// <summary>
    /// Loads user settings from the settings file. If the file does not exist or cannot
    /// be read, returns default settings.
    /// </summary>
    /// <returns>The loaded <see cref="UserSettings"/>, or a default instance on failure.</returns>
    public UserSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsFilePath))
                return new UserSettings();

            string json = File.ReadAllText(SettingsFilePath);
            return JsonSerializer.Deserialize<UserSettings>(json, JsonOptions) ?? new UserSettings();
        }
        catch
        {
            // If settings are corrupt or unreadable, return defaults rather than crashing
            return new UserSettings();
        }
    }

    /// <summary>
    /// Saves the specified user settings to the settings file. Creates the settings
    /// directory if it does not already exist.
    /// </summary>
    /// <param name="settings">The settings to persist.</param>
    public void Save(UserSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);

        try
        {
            Directory.CreateDirectory(SettingsDirectory);
            string json = JsonSerializer.Serialize(settings, JsonOptions);
            File.WriteAllText(SettingsFilePath, json);
        }
        catch
        {
            // Silently fail on save errors (e.g., permissions). The application should
            // continue working with in-memory settings.
        }
    }
}

/// <summary>
/// Data class representing persisted user preferences for the ASCII Render application.
/// </summary>
public class UserSettings
{
    /// <summary>
    /// The number of character columns in the ASCII output.
    /// </summary>
    [JsonPropertyName("outputColumns")]
    public int OutputColumns { get; set; } = 80;

    /// <summary>
    /// The name of the selected character ramp preset (e.g., "Standard", "Detailed").
    /// </summary>
    [JsonPropertyName("selectedRamp")]
    public string SelectedRamp { get; set; } = "Standard";

    /// <summary>
    /// Whether brightness inversion is enabled.
    /// </summary>
    [JsonPropertyName("invertBrightness")]
    public bool InvertBrightness { get; set; }

    /// <summary>
    /// The file path of the last opened image, if any.
    /// </summary>
    [JsonPropertyName("lastFilePath")]
    public string? LastFilePath { get; set; }

    /// <summary>
    /// Whether the learn panel was visible when the application was last closed.
    /// </summary>
    [JsonPropertyName("isLearnPanelVisible")]
    public bool IsLearnPanelVisible { get; set; } = true;
}
