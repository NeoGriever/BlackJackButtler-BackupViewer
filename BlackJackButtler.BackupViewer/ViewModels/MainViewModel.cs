using System;
using System.Windows.Input;
using BlackJackButtler.BackupViewer.Services;

namespace BlackJackButtler.BackupViewer.ViewModels;

public class MainViewModel : ViewModelBase
{
    private string _statusText = "";
    private string _currentPath = "";
    private string _browseFilePath = "";
    private bool _isLoaded;

    private ConfigTabViewModel? _configTab;
    private SessionTabViewModel? _sessionTab;
    private StatsTabViewModel? _statsTab;

    public string StatusText
    {
        get => _statusText;
        set => SetField(ref _statusText, value);
    }

    public string CurrentPath
    {
        get => _currentPath;
        set => SetField(ref _currentPath, value);
    }

    public string BrowseFilePath
    {
        get => _browseFilePath;
        set
        {
            if (SetField(ref _browseFilePath, value))
                TryLoadFromBrowsePath();
        }
    }

    public bool IsLoaded
    {
        get => _isLoaded;
        set => SetField(ref _isLoaded, value);
    }

    public ConfigTabViewModel? ConfigTab
    {
        get => _configTab;
        set => SetField(ref _configTab, value);
    }

    public SessionTabViewModel? SessionTab
    {
        get => _sessionTab;
        set => SetField(ref _sessionTab, value);
    }

    public StatsTabViewModel? StatsTab
    {
        get => _statsTab;
        set => SetField(ref _statsTab, value);
    }

    public ICommand BrowseCommand { get; }
    public ICommand ReloadAllCommand { get; }

    // Callback set by MainWindow to show file picker
    public Func<System.Threading.Tasks.Task<string?>>? BrowseForFile { get; set; }

    public MainViewModel()
    {
        BrowseCommand = new RelayCommand(async _ => await BrowseAsync());
        ReloadAllCommand = new RelayCommand(_ => LoadFromFile(CurrentPath));

        // Try auto-detect
        var detected = PathDetector.AutoDetect();
        if (detected != null)
        {
            LoadFromFile(detected);
        }
        else
        {
            BrowseFilePath = PathDetector.GetDefaultPath();
            StatusText = "BlackJackButtler.json wurde nicht gefunden.";
        }
    }

    public void LoadFromFile(string filePath)
    {
        if (!PathDetector.IsValidConfigFile(filePath))
        {
            StatusText = $"Ungueltig: {filePath}";
            IsLoaded = false;
            return;
        }

        CurrentPath = filePath;
        PathDetector.SavePath(filePath);

        var dataDir = PathDetector.DeriveDataDir(filePath);
        var loader = new DataLoader(filePath, dataDir);

        ConfigTab = new ConfigTabViewModel(loader);
        SessionTab = new SessionTabViewModel(loader);
        StatsTab = new StatsTabViewModel(loader);

        IsLoaded = true;
        StatusText = $"Geladen: {filePath}";
    }

    private void TryLoadFromBrowsePath()
    {
        if (PathDetector.IsValidConfigFile(_browseFilePath))
            LoadFromFile(_browseFilePath);
    }

    private async System.Threading.Tasks.Task BrowseAsync()
    {
        if (BrowseForFile == null) return;

        var file = await BrowseForFile();
        if (file != null)
        {
            BrowseFilePath = file;
        }
    }
}

public class RelayCommand : ICommand
{
    private readonly Action<object?> _execute;
    private readonly Func<object?, bool>? _canExecute;

    public RelayCommand(Action<object?> execute, Func<object?, bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => _canExecute?.Invoke(parameter) ?? true;
    public void Execute(object? parameter) => _execute(parameter);

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
