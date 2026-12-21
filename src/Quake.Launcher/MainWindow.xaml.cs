using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace Quake.Launcher;

public partial class MainWindow : Window
{
    private readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "QuakeLauncher",
        "game-path.txt");

    private string? _gameFolderPath;
    private string? _launchExecutablePath;
    private readonly LaunchController _launchController = new();

    public MainWindow()
    {
        InitializeComponent();
        RestoreGamePath();
    }

    private void RestoreGamePath()
    {
        try
        {
            if (!File.Exists(_settingsPath))
                return;

            var savedPath = File.ReadAllText(_settingsPath).Trim();
            if (string.IsNullOrWhiteSpace(savedPath) || !Directory.Exists(savedPath))
                return;

            SetSelectedGameFolder(savedPath);
            AnalyzeSelectedFolder();
            GameStatusText.Text = "Saved folder restored and analyzed.";
        }
        catch (IOException)
        {
            GameStatusText.Text = "Could not read the saved game folder.";
        }
        catch (UnauthorizedAccessException)
        {
            GameStatusText.Text = "Access to saved game folder was denied.";
        }
    }

    private void SelectGameButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Select the GTA 6 installation folder",
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
            return;

        SetSelectedGameFolder(dialog.FolderName);
        SaveGameFolder(dialog.FolderName);
        AnalyzeSelectedFolder();
    }

    private void SetSelectedGameFolder(string path)
    {
        _gameFolderPath = path;
        GamePathText.Text = path;
        _launchExecutablePath = null;
        LaunchGameButton.IsEnabled = false;
        DetectedExecutableText.Text = "Not analyzed";
        AnalysisSummaryText.Text = "Analyzing installation structure…";
    }

    private void AnalyzeSelectedFolder()
    {
        if (string.IsNullOrWhiteSpace(_gameFolderPath))
            return;

        try
        {
            var analysis = GameDiscoveryService.AnalyzeFolder(_gameFolderPath);
            _launchExecutablePath = analysis.LaunchExecutable;
            DetectedExecutableText.Text = _launchExecutablePath ?? "No unambiguous entry point detected";
            AnalysisSummaryText.Text =
                $"Folders inspected: {analysis.DirectoryCount} • EXE files: {analysis.ExecutableCount}";

            LaunchGameButton.IsEnabled = analysis.CanLaunch;
            GameStatusText.Text = string.Join(Environment.NewLine, analysis.Notes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException
                                   or ArgumentException or NotSupportedException)
        {
            _launchExecutablePath = null;
            LaunchGameButton.IsEnabled = false;
            DetectedExecutableText.Text = "Unavailable";
            AnalysisSummaryText.Text = "Installation analysis failed.";
            GameStatusText.Text = ex.Message;
        }
    }

    private void LaunchGameButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_launchExecutablePath))
        {
            GameStatusText.Text = "Run installation analysis before launching.";
            LaunchGameButton.IsEnabled = false;
            return;
        }

        LaunchGameButton.IsEnabled = false;
        GameStatusText.Text = "Sending a standard Windows launch request…";

        var result = _launchController.Launch(_launchExecutablePath);
        GameStatusText.Text = result.Success
            ? $"{result.Message} Process ID: {result.ProcessId}. Confirm that the game window appears."
            : result.Message;

        LaunchGameButton.IsEnabled = result.Success;
    }

    private void SaveGameFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
            File.WriteAllText(_settingsPath, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GameStatusText.Text = "Folder selected, but Quake could not save its location.";
        }
    }
}