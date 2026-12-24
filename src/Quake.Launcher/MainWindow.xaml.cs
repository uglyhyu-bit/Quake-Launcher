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
    private readonly TelemetryRecorder _telemetryRecorder = new();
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
            _telemetryRecorder.Record(snapshot);
            if (_telemetryRecorder.IsRecording)
                TelemetryStatusText.Text = $"Запись идёт: {Path.GetFileName(_telemetryRecorder.CurrentFilePath)}";
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            MonitorStatusText.Text = $"Ошибка мониторинга: {ex.Message}";
        }
        finally
        {
            Interlocked.Exchange(ref _refreshInProgress, 0);
        }
    }

    protected override void OnClosed(EventArgs e)
    {
        _monitorTimer.Stop();
        _telemetryRecorder.Dispose();
        base.OnClosed(e);
    }

    private void ToggleTelemetryButton_Click(object sender, RoutedEventArgs e)
    {
        if (_telemetryRecorder.IsRecording)
        {
            _telemetryRecorder.Stop();
            TelemetryButton.Content = "НАЧАТЬ ЗАПИСЬ";
            TelemetryStatusText.Text = $"Отчёт сохранён: {_telemetryRecorder.CurrentFilePath}";
            return;
        }

        try
        {
            var path = _telemetryRecorder.Start();
            TelemetryButton.Content = "ОСТАНОВИТЬ ЗАПИСЬ";
            TelemetryStatusText.Text = $"Запись каждые 2 секунды: {path}";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            TelemetryStatusText.Text = $"Не удалось начать запись: {ex.Message}";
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
            GameStatusText.Text = "Сохранённая папка восстановлена, проверка Smart Discovery завершена.";
        }
        catch (IOException)
        {
            GameStatusText.Text = "Не удалось прочитать сохранённый путь к игре.";
        }
        catch (UnauthorizedAccessException)
        {
            GameStatusText.Text = "Нет доступа к сохранённой папке игры.";
        }
    }

    private void SelectGameButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog
        {
            Title = "Выберите папку с установленной GTA 6",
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
        DetectedExecutableText.Text = "Не проверено";
        AnalysisSummaryText.Text = "Поиск исполняемых файлов, скриптов, ярлыков и метаданных…";
        CandidateDetailsText.Text = "Здесь появятся результаты поиска.";
    }

    private void AnalyzeSelectedFolder()
    {
        if (string.IsNullOrWhiteSpace(_gameFolderPath))
            return;

        try
        {
            var analysis = GameDiscoveryService.AnalyzeFolder(_gameFolderPath);
            _launchExecutablePath = analysis.LaunchExecutable;
            DetectedExecutableText.Text = _launchExecutablePath ?? "Не удалось однозначно определить файл запуска";
            AnalysisSummaryText.Text =
                $"Folders: {analysis.DirectoryCount} • EXE: {analysis.ExecutableCount} • Scripts: {analysis.ScriptCount} • Shortcuts: {analysis.ShortcutCount} • Metadata: {analysis.MetadataCount}";

            CandidateDetailsText.Text = analysis.Candidates.Count == 0
                ? "Подходящие компоненты запуска по имени не найдены. Файлы конфигурации и манифесты учтены, но не используются как инструкции запуска."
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
            DetectedExecutableText.Text = "Недоступно";
            AnalysisSummaryText.Text = "Не удалось проверить папку игры.";
            CandidateDetailsText.Text = "Результаты поиска недоступны.";
            GameStatusText.Text = ex.Message;
        }
    }

    private void LaunchGameButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_launchExecutablePath))
        {
            GameStatusText.Text = "Сначала выполните проверку папки игры.";
            LaunchGameButton.IsEnabled = false;
            return;
        }

        LaunchGameButton.IsEnabled = false;
        GameStatusText.Text = "Проверка среды Quake и подготовка к запуску GTA 6…";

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
            GameStatusText.Text = "Папка выбрана, но Quake не удалось сохранить её расположение.";
        }
    }
}
