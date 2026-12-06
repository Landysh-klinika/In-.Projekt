using System;
using System.Runtime.InteropServices;
using Avalonia.Controls;

namespace HandMouse.App.Platform;

/// <summary>
/// Makes a window ignore the mouse (clicks go to the windows below), never take focus and stay out
/// of Alt+Tab - for the overlay indicator (ADR 0022). Windows only; elsewhere a no-op for now.
/// </summary>
internal static partial class ClickThrough
{
    private const int GwlExStyle = -20;
    private const long WsExTransparent = 0x20, WsExLayered = 0x80000, WsExToolWindow = 0x80, WsExNoActivate = 0x8000000;

    public static bool Apply(Window window)
    {
        if (!OperatingSystem.IsWindows())
            return false;
        var handle = window.TryGetPlatformHandle()?.Handle ?? IntPtr.Zero;
        if (handle == IntPtr.Zero)
            return false;
        var style = GetWindowLongPtr(handle, GwlExStyle);
        SetWindowLongPtr(handle, GwlExStyle, (IntPtr)((long)style | WsExTransparent | WsExLayered | WsExToolWindow | WsExNoActivate));
        return true;
    }

    [LibraryImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static partial IntPtr GetWindowLongPtr(IntPtr hWnd, int nIndex);

    [LibraryImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static partial IntPtr SetWindowLongPtr(IntPtr hWnd, int nIndex, IntPtr dwNewLong);
}
