using System;
using System.Runtime.InteropServices;
using System.Threading;
using HandMouse.Core.Settings;

namespace HandMouse.App.Platform;

public enum HotkeyResult
{
    Registered,
    Busy,
    Unsupported,
}

/// <summary>A system-wide hotkey (REQ §1.4, ADR 0021): works while other windows are focused.</summary>
public interface IGlobalHotkey : IDisposable
{
    /// <summary>Replaces any previous registration. <paramref name="pressed"/> runs on a background thread.</summary>
    HotkeyResult Register(Hotkey hotkey, Action pressed);

    void Unregister();
}

public static class GlobalHotkeyFactory
{
    public static IGlobalHotkey Create() =>
        OperatingSystem.IsWindows() ? new WindowsGlobalHotkey() : new UnsupportedGlobalHotkey();
}

internal sealed class UnsupportedGlobalHotkey : IGlobalHotkey
{
    public HotkeyResult Register(Hotkey hotkey, Action pressed) => HotkeyResult.Unsupported;

    public void Unregister()
    {
    }

    public void Dispose()
    {
    }
}

/// <summary>
/// Win32 <c>RegisterHotKey</c> on a dedicated thread with its own message loop: with a null window
/// handle, WM_HOTKEY is posted to that thread's queue, so no window is needed.
/// </summary>
internal sealed partial class WindowsGlobalHotkey : IGlobalHotkey
{
    private const int HotkeyId = 0x4D48; // "HM"
    private const uint WmHotkey = 0x0312;
    private const uint WmQuit = 0x0012;
    private const uint ModAlt = 0x1, ModControl = 0x2, ModShift = 0x4, ModWin = 0x8, ModNoRepeat = 0x4000;

    private Thread? _thread;
    private uint _threadId;

    public HotkeyResult Register(Hotkey hotkey, Action pressed)
    {
        Unregister();
        var vk = VirtualKey(hotkey.Key);
        var mods = ModNoRepeat
            | (hotkey.Modifiers.HasFlag(HotkeyModifiers.Alt) ? ModAlt : 0)
            | (hotkey.Modifiers.HasFlag(HotkeyModifiers.Ctrl) ? ModControl : 0)
            | (hotkey.Modifiers.HasFlag(HotkeyModifiers.Shift) ? ModShift : 0)
            | (hotkey.Modifiers.HasFlag(HotkeyModifiers.Win) ? ModWin : 0);

        var registered = new ManualResetEventSlim();
        var ok = false;
        var thread = new Thread(() =>
        {
            _threadId = GetCurrentThreadId();
            ok = RegisterHotKey(IntPtr.Zero, HotkeyId, mods, vk);
            registered.Set();
            if (!ok)
                return;
            try
            {
                while (GetMessage(out var msg, IntPtr.Zero, 0, 0) > 0)
                {
                    if (msg.message == WmHotkey && (int)msg.wParam == HotkeyId)
                        pressed();
                }
            }
            finally
            {
                UnregisterHotKey(IntPtr.Zero, HotkeyId);
            }
        })
        {
            IsBackground = true,
            Name = "global-hotkey",
        };
        thread.Start();
        registered.Wait();
        if (!ok)
            return HotkeyResult.Busy;
        _thread = thread;
        return HotkeyResult.Registered;
    }

    public void Unregister()
    {
        var thread = _thread;
        if (thread is null)
            return;
        _thread = null;
        PostThreadMessage(_threadId, WmQuit, IntPtr.Zero, IntPtr.Zero);
        thread.Join(1000);
    }

    public void Dispose() => Unregister();

    private static uint VirtualKey(string key) => key switch
    {
        { Length: 1 } => key[0], // 'A'-'Z' and '0'-'9' are their own virtual-key codes
        ['F', ..] => (uint)(0x70 + int.Parse(key[1..], System.Globalization.CultureInfo.InvariantCulture) - 1),
        "Space" => 0x20,
        "Pause" => 0x13,
        "Insert" => 0x2D,
        "Home" => 0x24,
        "End" => 0x23,
        "PageUp" => 0x21,
        "PageDown" => 0x22,
        _ => throw new ArgumentException($"unsupported key {key}"),
    };

    [StructLayout(LayoutKind.Sequential)]
    private struct Msg
    {
        public IntPtr hwnd;
        public uint message;
        public IntPtr wParam;
        public IntPtr lParam;
        public uint time;
        public int ptX;
        public int ptY;
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool UnregisterHotKey(IntPtr hWnd, int id);

    [LibraryImport("user32.dll", EntryPoint = "GetMessageW")]
    private static partial int GetMessage(out Msg lpMsg, IntPtr hWnd, uint wMsgFilterMin, uint wMsgFilterMax);

    [LibraryImport("user32.dll", EntryPoint = "PostThreadMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool PostThreadMessage(uint idThread, uint msg, IntPtr wParam, IntPtr lParam);

    [LibraryImport("kernel32.dll")]
    private static partial uint GetCurrentThreadId();
}
