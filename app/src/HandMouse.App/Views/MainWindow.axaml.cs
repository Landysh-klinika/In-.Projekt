using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using HandMouse.App.ViewModels;

namespace HandMouse.App.Views;

public partial class MainWindow : Window
{
    private SettingsWindow? _settings;
    private HelpWindow? _help;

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

        viewModel.ShowHelp = () =>
        {
            if (_help is { IsVisible: true })
            {
                _help.Activate();
                return;
            }

            _help = new HelpWindow { DataContext = new HelpViewModel() };
            _help.Closed += (_, _) => _help = null;
            _help.Show(this);
        };

        // TikTok column: 9:16 of the content height, like the vertical videos (ADR 0026)
        SizeChanged += (_, e) => TikTokColumn.Width = Math.Max(320, (e.NewSize.Height - 60) * 9 / 16);

        // Arrows / Enter / Backspace drive the page model (same as gestures, REQ §2.1), except while
        // a combo box or text box needs them.
        AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Source is ComboBox or ComboBoxItem or TextBox)
                return;
            if (e.Key == Key.F1)
            {
                viewModel.ShowHelp?.Invoke();
                e.Handled = true;
                return;
            }

            if (e.Key == Key.T && e.KeyModifiers == (KeyModifiers.Control | KeyModifiers.Shift))
            {
                viewModel.ToggleTikTok();
                e.Handled = true;
                return;
            }

            if (e.KeyModifiers == KeyModifiers.None && viewModel.HandleKey(e.Key))
                e.Handled = true;
        }, RoutingStrategies.Tunnel);
    }
}
