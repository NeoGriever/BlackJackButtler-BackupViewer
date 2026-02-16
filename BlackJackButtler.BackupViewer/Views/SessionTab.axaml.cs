using System.Linq;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using BlackJackButtler.BackupViewer.ViewModels;

namespace BlackJackButtler.BackupViewer.Views;

public partial class SessionTab : UserControl
{
    public SessionTab()
    {
        InitializeComponent();

        DataContextChanged += (_, _) =>
        {
            if (DataContext is SessionTabViewModel vm)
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
            Title = "Export Session",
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
