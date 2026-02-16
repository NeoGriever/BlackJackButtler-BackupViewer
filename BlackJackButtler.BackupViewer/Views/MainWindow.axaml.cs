using System.Collections.Generic;
using System.Linq;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using BlackJackButtler.BackupViewer.ViewModels;

namespace BlackJackButtler.BackupViewer.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        DataContextChanged += (_, _) =>
        {
            if (DataContext is MainViewModel vm)
            {
                vm.BrowseForFile = BrowseForFileAsync;
            }
        };
    }

    private async System.Threading.Tasks.Task<string?> BrowseForFileAsync()
    {
        var topLevel = GetTopLevel(this);
        if (topLevel == null) return null;

        var result = await topLevel.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "BlackJackButtler.json auswaehlen",
            AllowMultiple = false,
            FileTypeFilter = new List<FilePickerFileType>
            {
                new("BlackJackButtler Config")
                {
                    Patterns = new List<string> { "BlackJackButtler.json" }
                },
                FilePickerFileTypes.All
            }
        });

        return result.FirstOrDefault()?.Path.LocalPath;
    }
}
