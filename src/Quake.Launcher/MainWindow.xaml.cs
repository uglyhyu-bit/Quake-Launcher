using Microsoft.Win32;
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
            if (string.IsNullOrWhiteSpace(savedPath) || !File.Exists(savedPath))
                return;

            SetSelectedGame(savedPath);
            GameStatusText.Text = "Previously selected game location restored.";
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

    private void ScanForGameButton_Click(object sender, RoutedEventArgs e)
    {
        GameStatusText.Text = "Searching common game folders...";
        ScanForGameButton.IsEnabled = false;

        try
        {
            var foundPath = GameDiscoveryService.FindGameExecutable();
            if (foundPath is null)
            {
                GameStatusText.Text = "Game not found automatically. Select its installation folder.";
                return;
            }

            SetSelectedGame(foundPath);
            SaveGamePath(foundPath);
            GameStatusText.Text = "Possible game executable found. Verify before launching.";
        }
        finally
        {
            ScanForGameButton.IsEnabled = true;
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

        GameStatusText.Text = "Searching the selected folder for the game...";
        var executablePath = GameDiscoveryService.FindGameExecutableInFolder(dialog.FolderName);

        if (executablePath is null)
        {
            GameStatusText.Text = "No GTA-named executable was found in that folder. Select the main game installation folder.";
            MessageBox.Show(
                this,
                "Quake could not find a GTA-named .exe in the selected folder or its subfolders. Make sure you selected the actual game installation folder.",
                "Game executable not found",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        SetSelectedGame(executablePath);
        SaveGamePath(executablePath);
        GameStatusText.Text = "Game folder scanned. Executable found and location saved.";
    }

    private void SaveGamePath(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_settingsPath)!);
            File.WriteAllText(_settingsPath, path);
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
            GameStatusText.Text = "Select a valid game installation folder first.";
            LaunchGameButton.IsEnabled = false;
            return;
        }

        var profile = new LaunchProfile(_gameExecutablePath);
        var result = _launchController.Launch(profile);

        GameStatusText.Text = result.Message;
        if (!result.Success)
        {
            MessageBox.Show(
                this,
                result.Message,
                "Quake Launcher",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }
}