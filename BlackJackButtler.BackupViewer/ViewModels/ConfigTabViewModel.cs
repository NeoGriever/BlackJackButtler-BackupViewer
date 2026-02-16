using System;
using System.Windows.Input;
using BlackJackButtler.BackupViewer.Services;

namespace BlackJackButtler.BackupViewer.ViewModels;

public class ConfigTabViewModel : ViewModelBase
{
    private readonly DataLoader _loader;
    private string _jsonText = "";
    private string _summary = "";
    private string _statusText = "";

    public string JsonText
    {
        get => _jsonText;
        set => SetField(ref _jsonText, value);
    }

    public string Summary
    {
        get => _summary;
        set => SetField(ref _summary, value);
    }

    public string StatusText
    {
        get => _statusText;
        set => SetField(ref _statusText, value);
    }

    public ICommand ReloadCommand { get; }
    public ICommand SaveBackCommand { get; }

    // Set by the View to provide SaveFileDialog
    public Func<string, System.Threading.Tasks.Task<string?>>? SaveFileDialog { get; set; }
    public ICommand SaveAsCommand { get; }

    public ConfigTabViewModel(DataLoader loader)
    {
        _loader = loader;

        ReloadCommand = new RelayCommand(_ => Reload());
        SaveBackCommand = new RelayCommand(_ => SaveBack());
        SaveAsCommand = new RelayCommand(async _ => await SaveAsAsync());

        Reload();
    }

    public void Reload()
    {
        var raw = _loader.LoadConfigRaw();
        if (raw == null)
        {
            JsonText = "";
            Summary = "Configuration.json not found.";
            StatusText = "No config file found";
            return;
        }

        JsonText = raw;

        var parsed = _loader.LoadConfigParsed();
        Summary = parsed != null
            ? DataLoader.ExtractConfigSummary(parsed)
            : "Could not parse configuration.";

        StatusText = $"Loaded at {DateTime.Now:HH:mm:ss}";
    }

    private void SaveBack()
    {
        if (!DataLoader.IsValidJson(JsonText))
        {
            StatusText = "Invalid JSON — cannot save.";
            return;
        }

        try
        {
            _loader.SaveConfigBack(JsonText);
            StatusText = $"Saved back at {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            StatusText = $"Save failed: {ex.Message}";
        }
    }

    private async System.Threading.Tasks.Task SaveAsAsync()
    {
        if (SaveFileDialog == null) return;

        if (!DataLoader.IsValidJson(JsonText))
        {
            StatusText = "Invalid JSON — cannot export.";
            return;
        }

        var path = await SaveFileDialog("Configuration.json");
        if (path != null)
        {
            try
            {
                _loader.SaveToFile(path, JsonText);
                StatusText = $"Exported to: {path}";
            }
            catch (Exception ex)
            {
                StatusText = $"Export failed: {ex.Message}";
            }
        }
    }
}
