using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using AsciiRender.App.Services;
using AsciiRender.Core;
using Microsoft.Win32;

namespace AsciiRender.App.ViewModels;

/// <summary>
/// Primary view model for the ASCII Art Renderer main window. Manages all user-facing
/// state including image loading, render configuration, ASCII output, and the learn panel.
/// Follows the MVVM pattern with <see cref="ICommand"/> properties for all user actions.
/// </summary>
public class MainViewModel : ViewModelBase
{
    private readonly SettingsService _settingsService;
    private readonly WpfImageLoader _imageLoader;
    private IRenderService? _renderService;

    private int _outputColumns = 80;
    private string _selectedRamp = "Standard";
    private bool _invertBrightness;
    private BitmapImage? _originalImageSource;
    private string _asciiOutput = string.Empty;
    private string _statusText = "Ready. Import an image to get started.";
    private string _renderTimeText = string.Empty;
    private bool _isLearnPanelVisible = true;
    private string _selectedCellInfo = string.Empty;
    private bool _isRendering;
    private string? _imageFilePath;
    private byte[]? _loadedImageBytes;
    private RenderResult? _lastRenderResult;
    private string _imageDimensionsText = string.Empty;
    private string _outputSizeText = string.Empty;

    /// <summary>
    /// Initializes a new instance of <see cref="MainViewModel"/>, loading persisted
    /// user settings and preparing commands.
    /// </summary>
    public MainViewModel()
    {
        _settingsService = new SettingsService();
        _imageLoader = new WpfImageLoader();

        // Initialize available ramps from Core presets
        var presets = CharacterRamps.GetAllPresets();
        foreach (var preset in presets)
        {
            AvailableRamps.Add(preset.Key);
        }

        // Initialize commands
        ImportCommand = new RelayCommand(ExecuteImport);
        RenderCommand = new AsyncRelayCommand(ExecuteRenderAsync, CanExecuteRender);
        ExportCommand = new RelayCommand(ExecuteExport, CanExecuteExport);
        CopyCommand = new RelayCommand(ExecuteCopy, CanExecuteCopy);
        ToggleLearnPanelCommand = new RelayCommand(ExecuteToggleLearnPanel);

        // Load persisted settings
        LoadSettings();
    }

    // ────────────────────────────────────────────────────────────────────
    // Properties
    // ────────────────────────────────────────────────────────────────────

    /// <summary>
    /// The number of character columns in the ASCII output. Controls the horizontal
    /// resolution of the rendered ASCII art. Valid range: 20-200.
    /// </summary>
    public int OutputColumns
    {
        get => _outputColumns;
        set => SetProperty(ref _outputColumns, Math.Clamp(value, 20, 200));
    }

    /// <summary>
    /// The name of the currently selected character ramp preset (e.g., "Standard", "Detailed").
    /// </summary>
    public string SelectedRamp
    {
        get => _selectedRamp;
        set => SetProperty(ref _selectedRamp, value ?? "Standard");
    }

    /// <summary>
    /// The collection of available character ramp preset names for the ramp selector.
    /// </summary>
    public ObservableCollection<string> AvailableRamps { get; } = new();

    /// <summary>
    /// When <c>true</c>, brightness mapping is inverted so bright pixels map to dark
    /// characters and vice versa.
    /// </summary>
    public bool InvertBrightness
    {
        get => _invertBrightness;
        set => SetProperty(ref _invertBrightness, value);
    }

    /// <summary>
    /// The WPF bitmap source for displaying the original loaded image in the preview pane.
    /// </summary>
    public BitmapImage? OriginalImageSource
    {
        get => _originalImageSource;
        private set => SetProperty(ref _originalImageSource, value);
    }

    /// <summary>
    /// The rendered ASCII art text. Bound to the ASCII output display area.
    /// </summary>
    public string AsciiOutput
    {
        get => _asciiOutput;
        private set => SetProperty(ref _asciiOutput, value);
    }

    /// <summary>
    /// Status bar text showing the current application state or the last operation result.
    /// </summary>
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    /// <summary>
    /// Text showing the render time of the last operation.
    /// </summary>
    public string RenderTimeText
    {
        get => _renderTimeText;
        private set => SetProperty(ref _renderTimeText, value);
    }

    /// <summary>
    /// Text showing the dimensions of the loaded image.
    /// </summary>
    public string ImageDimensionsText
    {
        get => _imageDimensionsText;
        private set => SetProperty(ref _imageDimensionsText, value);
    }

    /// <summary>
    /// Text showing the dimensions of the ASCII output grid.
    /// </summary>
    public string OutputSizeText
    {
        get => _outputSizeText;
        private set => SetProperty(ref _outputSizeText, value);
    }

    /// <summary>
    /// Controls visibility of the educational "Learn" panel on the right side.
    /// </summary>
    public bool IsLearnPanelVisible
    {
        get => _isLearnPanelVisible;
        set => SetProperty(ref _isLearnPanelVisible, value);
    }

    /// <summary>
    /// Diagnostic information about the currently hovered ASCII cell, including
    /// brightness and character mapping details.
    /// </summary>
    public string SelectedCellInfo
    {
        get => _selectedCellInfo;
        set => SetProperty(ref _selectedCellInfo, value);
    }

    /// <summary>
    /// Indicates whether a render operation is currently in progress.
    /// Used to disable controls and show progress feedback.
    /// </summary>
    public bool IsRendering
    {
        get => _isRendering;
        private set => SetProperty(ref _isRendering, value);
    }

    /// <summary>
    /// The file system path of the currently loaded image.
    /// </summary>
    public string? ImageFilePath
    {
        get => _imageFilePath;
        private set => SetProperty(ref _imageFilePath, value);
    }

    // ────────────────────────────────────────────────────────────────────
    // Commands
    // ────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Opens a file dialog to select and load an image file (PNG, JPG, BMP, GIF).
    /// </summary>
    public ICommand ImportCommand { get; }

    /// <summary>
    /// Renders the loaded image to ASCII art using the current configuration settings.
    /// </summary>
    public ICommand RenderCommand { get; }

    /// <summary>
    /// Saves the current ASCII output to a text file via a save file dialog.
    /// </summary>
    public ICommand ExportCommand { get; }

    /// <summary>
    /// Copies the current ASCII output to the system clipboard.
    /// </summary>
    public ICommand CopyCommand { get; }

    /// <summary>
    /// Toggles the visibility of the educational learn panel.
    /// </summary>
    public ICommand ToggleLearnPanelCommand { get; }

    // ────────────────────────────────────────────────────────────────────
    // Render service injection
    // ────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Sets the <see cref="IRenderService"/> implementation used for rendering.
    /// This allows the view model to be decoupled from a specific render implementation.
    /// </summary>
    /// <param name="renderService">The render service to use.</param>
    public void SetRenderService(IRenderService renderService)
    {
        _renderService = renderService ?? throw new ArgumentNullException(nameof(renderService));
    }

    // ────────────────────────────────────────────────────────────────────
    // Cell inspector support
    // ────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Updates <see cref="SelectedCellInfo"/> based on the character position in the ASCII
    /// output text. Called when the user hovers over or clicks on the ASCII output area.
    /// </summary>
    /// <param name="charIndex">
    /// The zero-based character index within <see cref="AsciiOutput"/>.
    /// </param>
    public void InspectCellAtIndex(int charIndex)
    {
        if (_lastRenderResult == null || string.IsNullOrEmpty(AsciiOutput) || charIndex < 0)
        {
            SelectedCellInfo = string.Empty;
            return;
        }

        // Calculate row and column from the flat character index
        string[] lines = AsciiOutput.Split('\n');
        int currentIndex = 0;
        for (int row = 0; row < lines.Length; row++)
        {
            int lineLength = lines[row].Length;
            if (charIndex < currentIndex + lineLength)
            {
                int col = charIndex - currentIndex;
                if (row < _lastRenderResult.Height && col < _lastRenderResult.Width)
                {
                    CellInfo cell = _lastRenderResult.CellData[row, col];
                    SelectedCellInfo = $"Cell [{row},{col}]  |  " +
                                       $"Brightness: {cell.AverageBrightness:P1}  |  " +
                                       $"Character: '{cell.Character}'  |  " +
                                       $"Ramp Index: {cell.CharIndex}";
                }
                return;
            }
            // +1 for the newline character
            currentIndex += lineLength + 1;
        }

        SelectedCellInfo = string.Empty;
    }

    // ────────────────────────────────────────────────────────────────────
    // Command implementations
    // ────────────────────────────────────────────────────────────────────

    private void ExecuteImport(object? parameter)
    {
        try
        {
            var dialog = new OpenFileDialog
            {
                Title = "Select an image to render as ASCII art",
                Filter = "Image Files|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tiff;*.tif|" +
                         "PNG Files|*.png|JPEG Files|*.jpg;*.jpeg|" +
                         "BMP Files|*.bmp|All Files|*.*",
                CheckFileExists = true
            };

            if (dialog.ShowDialog() != true)
                return;

            ImageFilePath = dialog.FileName;
            _loadedImageBytes = File.ReadAllBytes(dialog.FileName);

            // Create a BitmapImage for the preview
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(dialog.FileName, UriKind.Absolute);
            bitmap.EndInit();
            bitmap.Freeze();

            OriginalImageSource = bitmap;
            ImageDimensionsText = $"Image: {bitmap.PixelWidth} x {bitmap.PixelHeight}";
            StatusText = $"Loaded: {Path.GetFileName(dialog.FileName)} ({bitmap.PixelWidth}x{bitmap.PixelHeight})";

            // Clear previous output
            AsciiOutput = string.Empty;
            RenderTimeText = string.Empty;
            OutputSizeText = string.Empty;
            SelectedCellInfo = string.Empty;
            _lastRenderResult = null;

            SaveSettings();
        }
        catch (Exception ex)
        {
            StatusText = $"Error loading image: {ex.Message}";
            OriginalImageSource = null;
            _loadedImageBytes = null;
        }
    }

    private bool CanExecuteRender() => _loadedImageBytes != null && !IsRendering;

    private async Task ExecuteRenderAsync()
    {
        if (_loadedImageBytes == null)
        {
            StatusText = "No image loaded. Please import an image first.";
            return;
        }

        if (_renderService == null)
        {
            StatusText = "Render service not available. The application may not be fully initialized.";
            return;
        }

        IsRendering = true;
        StatusText = "Rendering...";

        try
        {
            // Resolve the character ramp from the selected preset name
            string rampChars = CharacterRamps.Standard;
            if (CharacterRamps.TryGetPreset(SelectedRamp, out string? preset) && preset != null)
            {
                rampChars = preset;
            }

            var config = new RenderConfig
            {
                OutputColumns = OutputColumns,
                CharacterRamp = rampChars,
                InvertBrightness = InvertBrightness
            };

            // Run the render on a background thread to keep UI responsive
            byte[] imageBytes = _loadedImageBytes;
            RenderResult result = await Task.Run(() => _renderService.Render(imageBytes, config));

            _lastRenderResult = result;
            AsciiOutput = result.AsciiText;
            RenderTimeText = $"Render: {result.RenderTimeMs:F1} ms";
            OutputSizeText = $"Output: {result.Width} x {result.Height} chars";
            StatusText = $"Rendered successfully in {result.RenderTimeMs:F1} ms  |  " +
                         $"Grid: {result.Width}x{result.Height}  |  " +
                         $"Ramp: {SelectedRamp} ({rampChars.Length} levels)";

            SaveSettings();
        }
        catch (Exception ex)
        {
            StatusText = $"Render error: {ex.Message}";
            AsciiOutput = string.Empty;
            _lastRenderResult = null;
        }
        finally
        {
            IsRendering = false;
        }
    }

    private bool CanExecuteExport() => !string.IsNullOrEmpty(AsciiOutput);

    private void ExecuteExport(object? parameter)
    {
        try
        {
            var dialog = new SaveFileDialog
            {
                Title = "Save ASCII Art",
                Filter = "Text Files|*.txt|All Files|*.*",
                DefaultExt = ".txt",
                FileName = ImageFilePath != null
                    ? Path.GetFileNameWithoutExtension(ImageFilePath) + "_ascii.txt"
                    : "ascii_art.txt"
            };

            if (dialog.ShowDialog() != true)
                return;

            File.WriteAllText(dialog.FileName, AsciiOutput);
            StatusText = $"Exported to: {dialog.FileName}";
        }
        catch (Exception ex)
        {
            StatusText = $"Export error: {ex.Message}";
        }
    }

    private bool CanExecuteCopy() => !string.IsNullOrEmpty(AsciiOutput);

    private void ExecuteCopy(object? parameter)
    {
        try
        {
            Clipboard.SetText(AsciiOutput);
            StatusText = "ASCII art copied to clipboard.";
        }
        catch (Exception ex)
        {
            StatusText = $"Copy error: {ex.Message}";
        }
    }

    private void ExecuteToggleLearnPanel(object? parameter)
    {
        IsLearnPanelVisible = !IsLearnPanelVisible;
        SaveSettings();
    }

    // ────────────────────────────────────────────────────────────────────
    // Settings persistence
    // ────────────────────────────────────────────────────────────────────

    private void LoadSettings()
    {
        var settings = _settingsService.Load();
        _outputColumns = Math.Clamp(settings.OutputColumns, 20, 200);
        _selectedRamp = settings.SelectedRamp;
        _invertBrightness = settings.InvertBrightness;
        _isLearnPanelVisible = settings.IsLearnPanelVisible;

        // Validate that the loaded ramp name is in the available presets
        if (!AvailableRamps.Contains(_selectedRamp))
        {
            _selectedRamp = "Standard";
        }

        // Notify UI of loaded values
        OnPropertyChanged(nameof(OutputColumns));
        OnPropertyChanged(nameof(SelectedRamp));
        OnPropertyChanged(nameof(InvertBrightness));
        OnPropertyChanged(nameof(IsLearnPanelVisible));

        // Try to reload the last opened image
        if (!string.IsNullOrEmpty(settings.LastFilePath) && File.Exists(settings.LastFilePath))
        {
            try
            {
                ImageFilePath = settings.LastFilePath;
                _loadedImageBytes = File.ReadAllBytes(settings.LastFilePath);

                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.UriSource = new Uri(settings.LastFilePath, UriKind.Absolute);
                bitmap.EndInit();
                bitmap.Freeze();

                OriginalImageSource = bitmap;
                ImageDimensionsText = $"Image: {bitmap.PixelWidth} x {bitmap.PixelHeight}";
                StatusText = $"Restored: {Path.GetFileName(settings.LastFilePath)}";
            }
            catch
            {
                // If the previously saved image can't be loaded, just ignore it
                StatusText = "Ready. Import an image to get started.";
            }
        }
    }

    private void SaveSettings()
    {
        var settings = new UserSettings
        {
            OutputColumns = OutputColumns,
            SelectedRamp = SelectedRamp,
            InvertBrightness = InvertBrightness,
            LastFilePath = ImageFilePath,
            IsLearnPanelVisible = IsLearnPanelVisible
        };
        _settingsService.Save(settings);
    }
}
