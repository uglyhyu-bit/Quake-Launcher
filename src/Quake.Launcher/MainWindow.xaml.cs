using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Quake.Launcher;

public partial class MainWindow : Window
{
    private readonly string _settingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "QuakeLauncher",
        "game-path.txt");

    private string? _gameExecutablePath;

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
            if (string.IsNullOrWhiteSpace(savedPath) || !File.Exists(savedPath))
                return;

            SetSelectedGame(savedPath);
            GameStatusText.Text = "Previously selected game file restored.";
        }
        catch (IOException)
        {
            GameStatusText.Text = "Could not read the saved game location.";
        }
        catch (UnauthorizedAccessException)
        {
            GameStatusText.Text = "Access to saved game location was denied.";
        }
    }

    private void SelectGameButton_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = "Select the GTA 6 game executable",
            Filter = "Application files (*.exe)|*.exe",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialog.ShowDialog(this) != true)
            return;

        SetSelectedGame(dialog.FileName);

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
            File.WriteAllText(_settingsPath, _gameExecutablePath);
            GameStatusText.Text = "Game file selected and saved for next time.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            GameStatusText.Text = "Game selected, but its location could not be saved.";
        }
    }

    private void SetSelectedGame(string path)
    {
        _gameExecutablePath = path;
        GamePathText.Text = path;
        LaunchGameButton.IsEnabled = true;
    }

    private void LaunchGameButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_gameExecutablePath) ||
            !File.Exists(_gameExecutablePath))
        {
            GameStatusText.Text = "Select a valid game executable first.";
            LaunchGameButton.IsEnabled = false;
            return;
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = _gameExecutablePath,
                WorkingDirectory = Path.GetDirectoryName(_gameExecutablePath)!,
                UseShellExecute = true
            };

            Process.Start(startInfo);
            GameStatusText.Text = "Launch request sent to Windows.";
        }
        catch (Exception ex)
        {
            GameStatusText.Text = "Could not start the selected file.";
            MessageBox.Show(
                this,
                $"Windows could not start the selected file.\n\n{ex.Message}",
                "Quake Launcher",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}