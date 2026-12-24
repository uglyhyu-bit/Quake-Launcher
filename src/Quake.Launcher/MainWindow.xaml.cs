using System.IO;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Quake.Launcher;

public partial class MainWindow : Window
{
    private readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "QuakeLauncher",
        "game-path.txt");

    private readonly LaunchController _launchController = new();
    private readonly DispatcherTimer _monitorTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private string? _gameFolderPath;
    private string? _launchExecutablePath;
    private bool _monitorReadInProgress;

    public MainWindow()
    {
        InitializeComponent();
        RestoreGamePath();

        _monitorTimer.Tick += async (_, _) => await RefreshHardwareAsync();
        Loaded += async (_, _) =>
        {
            await RefreshHardwareAsync();
            _monitorTimer.Start();
        };
        Closed += (_, _) => _monitorTimer.Stop();
    }

    private async Task RefreshHardwareAsync()
    {
        if (_monitorReadInProgress) return;
        _monitorReadInProgress = true;

        try
        {
            var snapshot = await Task.Run(HardwareMonitor.Read);
            CpuValueText.Text = $"{snapshot.CpuPercent:0}%";
            CpuBar.Value = snapshot.CpuPercent;

            RamValueText.Text = snapshot.RamTotalGiB > 0
                ? $"{snapshot.RamUsedGiB:0.0} / {snapshot.RamTotalGiB:0.0} GB"
                : "Unavailable";
            RamBar.Value = snapshot.RamTotalGiB > 0
                ? snapshot.RamUsedGiB / snapshot.RamTotalGiB * 100
                : 0;

            GpuNameText.Text = snapshot.GpuName;
            if (snapshot.VramUsedMiB.HasValue && snapshot.VramTotalMiB.HasValue)
            {
                var used = snapshot.VramUsedMiB.Value;
                var total = snapshot.VramTotalMiB.Value;
                VramValueText.Text = $"{used / 1024:0.00} / {total / 1024:0.00} GB";
                VramBar.Value = total > 0 ? Math.Clamp(used / total * 100, 0, 100) : 0;
                GpuLoadText.Text = snapshot.GpuPercent.HasValue
                    ? $"GPU load: {snapshot.GpuPercent:0}%"
                    : "GPU load: unavailable";
            }
            else
            {
                VramValueText.Text = "Unavailable";
                VramBar.Value = 0;
                GpuLoadText.Text = snapshot.GpuStatus;
            }

            MonitorUpdatedText.Text = $"Updated {DateTime.Now:HH:mm:ss} • read-only monitoring";
        }
        catch (Exception ex)
        {
            MonitorUpdatedText.Text = $"Monitor error: {ex.Message}";
        }
        finally
        {
            _monitorReadInProgress = false;
        }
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
