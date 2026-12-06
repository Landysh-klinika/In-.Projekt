using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;
using HandMouse.App.ViewModels;

namespace HandMouse.App.Views;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
    }

    public SettingsWindow(SettingsViewModel viewModel)
        : this()
    {
        DataContext = viewModel;
        viewModel.PickFolder = PickFolderAsync;
        Opened += (_, _) => viewModel.RefreshCamerasCommand.Execute(null);
    }

    private async Task<string?> PickFolderAsync(string current)
    {
        var start = await StorageProvider.TryGetFolderFromPathAsync(current);
        var result = await StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            SuggestedStartLocation = start,
        });
        return result.FirstOrDefault()?.TryGetLocalPath();
    }
}
