using System.Linq;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using BlackJackButtler.BackupViewer.ViewModels;

namespace BlackJackButtler.BackupViewer.Views;

public partial class StatsTab : UserControl
{
    public StatsTab()
    {
        InitializeComponent();

        DataContextChanged += (_, _) =>
        {
            if (DataContext is StatsTabViewModel vm)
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
            Title = "Export",
            SuggestedFileName = defaultName,
            FileTypeChoices = new[]
            {
                new FilePickerFileType("JSON") { Patterns = new[] { "*.json" } },
                new FilePickerFileType("Text") { Patterns = new[] { "*.txt" } },
                new FilePickerFileType("All Files") { Patterns = new[] { "*" } }
            }
        });

        return result?.Path.LocalPath;
    }
}
