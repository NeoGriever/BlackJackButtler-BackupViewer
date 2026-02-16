using System;
using System.Windows.Input;
using BlackJackButtler.BackupViewer.Services;

namespace BlackJackButtler.BackupViewer.ViewModels;

public class SessionTabViewModel : ViewModelBase
{
    private readonly DataLoader _loader;
    private string _jsonText = "";
    private string _summary = "";
    private string _statusText = "";
    private bool _hasSession;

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

    public bool HasSession
    {
        get => _hasSession;
        set => SetField(ref _hasSession, value);
    }

    public ICommand ReloadCommand { get; }
    public ICommand SaveBackCommand { get; }
    public ICommand ExportCommand { get; }

    // Set by the View to provide SaveFileDialog
    public Func<string, System.Threading.Tasks.Task<string?>>? SaveFileDialog { get; set; }

    public SessionTabViewModel(DataLoader loader)
    {
        _loader = loader;

        ReloadCommand = new RelayCommand(_ => Reload());
        SaveBackCommand = new RelayCommand(_ => SaveBack());
        ExportCommand = new RelayCommand(async _ => await ExportAsync());

        Reload();
    }

    public void Reload()
    {
        if (!_loader.SessionExists)
        {
            HasSession = false;
            JsonText = "";
            Summary = "No active session found (active_session.json does not exist).";
            StatusText = "No session file";
            return;
        }

        HasSession = true;

        var raw = _loader.LoadSessionRaw();
        JsonText = raw ?? "";

        var parsed = _loader.LoadSessionParsed();
        Summary = parsed != null
            ? DataLoader.ExtractSessionSummary(parsed)
            : "Could not parse session data.";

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
            _loader.SaveSessionBack(JsonText);
            StatusText = $"Saved back at {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            StatusText = $"Save failed: {ex.Message}";
        }
    }

    private async System.Threading.Tasks.Task ExportAsync()
    {
        if (SaveFileDialog == null) return;

        if (!DataLoader.IsValidJson(JsonText))
        {
            StatusText = "Invalid JSON — cannot export.";
            return;
        }

        var path = await SaveFileDialog("active_session.json");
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
