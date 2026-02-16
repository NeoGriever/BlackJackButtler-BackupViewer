using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Input;
using BlackJackButtler.BackupViewer.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace BlackJackButtler.BackupViewer.ViewModels;

public class StatsTabViewModel : ViewModelBase
{
    private readonly DataLoader _loader;
    private string _statsSummary = "";
    private List<string> _logFiles = new();
    private int _selectedLogIndex = -1;
    private string _logContent = "";
    private string _statusText = "";

    public string StatsSummary
    {
        get => _statsSummary;
        set => SetField(ref _statsSummary, value);
    }

    public List<string> LogFiles
    {
        get => _logFiles;
        set => SetField(ref _logFiles, value);
    }

    public List<string> LogFileNames => LogFiles.Select(Path.GetFileName).ToList()!;

    public int SelectedLogIndex
    {
        get => _selectedLogIndex;
        set
        {
            if (SetField(ref _selectedLogIndex, value))
                LoadSelectedLog();
        }
    }

    public string LogContent
    {
        get => _logContent;
        set => SetField(ref _logContent, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetField(ref _statusText, value);
    }

    public ICommand ReloadCommand { get; }
    public ICommand ExportStatsCommand { get; }
    public ICommand ExportLogCommand { get; }

    // Set by the View to provide SaveFileDialog
    public Func<string, System.Threading.Tasks.Task<string?>>? SaveFileDialog { get; set; }

    public StatsTabViewModel(DataLoader loader)
    {
        _loader = loader;

        ReloadCommand = new RelayCommand(_ => Reload());
        ExportStatsCommand = new RelayCommand(async _ => await ExportStatsAsync());
        ExportLogCommand = new RelayCommand(async _ => await ExportLogAsync());

        Reload();
    }

    public void Reload()
    {
        var config = _loader.LoadConfigParsed();
        StatsSummary = config != null
            ? DataLoader.ExtractStatsSummary(config)
            : "Could not load configuration.";

        LogFiles = _loader.GetLogFiles();
        OnPropertyChanged(nameof(LogFileNames));

        if (LogFiles.Count > 0)
            SelectedLogIndex = 0;
        else
            LogContent = "No log files found.";

        StatusText = $"Loaded at {DateTime.Now:HH:mm:ss}";
    }

    private void LoadSelectedLog()
    {
        if (_selectedLogIndex < 0 || _selectedLogIndex >= LogFiles.Count)
        {
            LogContent = "";
            return;
        }

        var content = _loader.LoadLogFile(LogFiles[_selectedLogIndex]);
        LogContent = content ?? "Could not read log file.";
    }

    private async System.Threading.Tasks.Task ExportStatsAsync()
    {
        if (SaveFileDialog == null) return;

        var config = _loader.LoadConfigParsed();
        if (config == null)
        {
            StatusText = "No config to export stats from.";
            return;
        }

        var export = new JObject
        {
            ["ExportedAt"] = DateTime.Now.ToString("o"),
            ["OverallIncome"] = config.Value<long>("OverallIncome"),
            ["OverallExpense"] = config.Value<long>("OverallExpense"),
            ["Profit"] = config.Value<long>("OverallIncome") - config.Value<long>("OverallExpense"),
            ["OverallRounds"] = config.Value<int>("OverallRounds"),
        };

        var path = await SaveFileDialog("bjb_stats_export.json");
        if (path != null)
        {
            try
            {
                _loader.SaveToFile(path, export.ToString(Formatting.Indented));
                StatusText = $"Stats exported to: {path}";
            }
            catch (Exception ex)
            {
                StatusText = $"Export failed: {ex.Message}";
            }
        }
    }

    private async System.Threading.Tasks.Task ExportLogAsync()
    {
        if (SaveFileDialog == null) return;

        if (_selectedLogIndex < 0 || _selectedLogIndex >= LogFiles.Count)
        {
            StatusText = "No log file selected.";
            return;
        }

        var sourceName = Path.GetFileName(LogFiles[_selectedLogIndex]);
        var path = await SaveFileDialog(sourceName ?? "log.txt");
        if (path != null)
        {
            try
            {
                _loader.SaveToFile(path, LogContent);
                StatusText = $"Log exported to: {path}";
            }
            catch (Exception ex)
            {
                StatusText = $"Export failed: {ex.Message}";
            }
        }
    }
}
