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
            GameStatusText.Text = "Saved folder restored and Smart Discovery analysis completed.";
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
        AnalysisSummaryText.Text = "Scanning executables, scripts, shortcuts and metadata…";
        CandidateDetailsText.Text = "Discovery results will appear here.";
    }

    private void AnalyzeSelectedFolder()
    {
        if (string.IsNullOrWhiteSpace(_gameFolderPath))
            return;

        try
        {
            var analysis = GameDiscoveryService.AnalyzeFolder(_gameFolderPath);
            _launchExecutablePath = analysis.LaunchExecutable;
            DetectedExecutableText.Text = _launchExecutablePath ?? "No unambiguous direct executable detected";
            AnalysisSummaryText.Text =
                $"Folders: {analysis.DirectoryCount} • EXE: {analysis.ExecutableCount} • Scripts: {analysis.ScriptCount} • Shortcuts: {analysis.ShortcutCount} • Metadata: {analysis.MetadataCount}";

            CandidateDetailsText.Text = analysis.Candidates.Count == 0
                ? "No likely launch components found by filename. Configuration and manifest files were counted but not interpreted as launch instructions."
                : string.Join(Environment.NewLine, analysis.Candidates.Select(c =>
                    $"[{c.Type} | score {c.Score}] {Path.GetRelativePath(_gameFolderPath, c.Path)}"));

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
            CandidateDetailsText.Text = "No discovery results are available.";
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
        GameStatusText.Text = "Checking VODKA runtime and preparing GTA 6…";

        var result = _launchController.Launch(_launchExecutablePath, _gameFolderPath ?? string.Empty);
        GameStatusText.Text = result.Success
            ? $"{result.Message} Runtime process ID: {result.ProcessId}. Confirm that the game window appears."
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
