using System;
using Avalonia.Controls;
using HandMouse.App.ViewModels;

namespace HandMouse.App.Views;

public partial class MainWindow : Window
{
    private SettingsWindow? _settings;

    public MainWindow()
    {
        InitializeComponent();
    }

    public MainWindow(MainWindowViewModel viewModel, Func<SettingsViewModel> settingsViewModel)
        : this()
    {
        DataContext = viewModel;
        viewModel.ShowSettings = () =>
        {
            if (_settings is { IsVisible: true })
            {
                _settings.Activate();
                return;
            }

            _settings = new SettingsWindow(settingsViewModel());
            _settings.Closed += (_, _) => _settings = null;
            _settings.Show(this);
        };
    }
}
