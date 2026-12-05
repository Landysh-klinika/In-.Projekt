using HandMouse.Core.Protocol;

namespace HandMouse.App.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    public string Greeting { get; } = $"HandMouse — skeleton (protocol v{ProtocolInfo.Version})";
}
