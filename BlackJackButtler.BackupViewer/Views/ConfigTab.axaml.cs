using System.Linq;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using BlackJackButtler.BackupViewer.ViewModels;

namespace BlackJackButtler.BackupViewer.Views;

public partial class ConfigTab : UserControl
{
    public ConfigTab()
    {
        InitializeComponent();

        DataContextChanged += (_, _) =>
        {
            if (DataContext is ConfigTabViewModel vm)
            {
                vm.SaveFileDialog = SaveFileDialogAsync;
            }
        };
    }

    private async System.Threading.Tasks.Task<string?> SaveFileDialogAsync(string defaultName)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel == null) return null;

        var result = await topLevel.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save Configuration",
            SuggestedFileName = defaultName,
            FileTypeChoices = new[]
            {
                new FilePickerFileType("JSON") { Patterns = new[] { "*.json" } },
                new FilePickerFileType("All Files") { Patterns = new[] { "*" } }
            }
        });

        return result?.Path.LocalPath;
    }
}
