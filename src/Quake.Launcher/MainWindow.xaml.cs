using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace Quake.Launcher;

public partial class MainWindow : Window
{
    private string? _gameExecutablePath;

    public MainWindow()
    {
        InitializeComponent();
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

        _gameExecutablePath = dialog.FileName;
        GamePathText.Text = _gameExecutablePath;
        GameStatusText.Text = "Game file selected. Ready to launch.";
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