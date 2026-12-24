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

    private string? _gameFolderPath;
    private string? _launchExecutablePath;
    private readonly LaunchController _launchController = new();
    private readonly HardwareMonitor _hardwareMonitor = new();
    private readonly DispatcherTimer _monitorTimer = new() { Interval = TimeSpan.FromSeconds(2) };
    private int _refreshInProgress;

    public MainWindow()
    {
        InitializeComponent();
        RestoreGamePath();
        _monitorTimer.Tick += async (_, _) => await RefreshHardwareAsync();
        _monitorTimer.Start();
        _ = RefreshHardwareAsync();
    }

    private async Task RefreshHardwareAsync()
    {
        if (Interlocked.Exchange(ref _refreshInProgress, 1) != 0)
            return;

        try
        {
            var snapshot = await _hardwareMonitor.ReadAsync();
            CpuValueText.Text = snapshot.CpuUsage;
            RamValueText.Text = snapshot.RamUsage;
            GpuValueText.Text = snapshot.GpuName;
            GpuUsageValueText.Text = snapshot.GpuUsage;
            VramValueText.Text = snapshot.DedicatedVram;
            MonitorStatusText.Text = snapshot.Status;
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            MonitorStatusText.Text = $"Monitor error: {ex.Message}";
        }
        finally
        {
            Interlocked.Exchange(ref _refreshInProgress, 0);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _monitorTimer.Stop();
        base.OnClosed(e);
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
        GameStatusText.Text = "Running Quake Runtime checks and preparing GTA 6…";

        var result = _launchController.Launch(_launchExecutablePath, _gameFolderPath ?? string.Empty);
        GameStatusText.Text = result.Success
            ? $"{result.Message} PID: {result.ProcessId}. Log: {result.LogFile}"
            : result.Message;

        LaunchGameButton.IsEnabled = true;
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
