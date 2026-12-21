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
            GameStatusText.Text = "Previously selected game folder restored.";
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
        GameStatusText.Text = "Game folder selected and saved.";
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
            GameStatusText.Text = "Game folder selected, but its location could not be saved.";
        }
    }

    private void SetSelectedGameFolder(string path)
    {
        _gameFolderPath = path;
        GamePathText.Text = path;
        LaunchGameButton.IsEnabled = false;
    }
}
