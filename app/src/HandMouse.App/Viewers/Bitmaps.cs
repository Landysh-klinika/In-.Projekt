using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SkiaSharp;

namespace HandMouse.App.Viewers;

/// <summary>Pixel copies into Avalonia bitmaps (PDF pages from SkiaSharp, video frames from LibVLC).</summary>
public static class Bitmaps
{
    /// <summary>A rendered PDF page (SKBitmap) as an Avalonia bitmap.</summary>
    public static WriteableBitmap FromSkia(SKBitmap source)
    {
        using var bgra = source.ColorType == SKColorType.Bgra8888 ? null : source.Copy(SKColorType.Bgra8888);
        var bitmap = bgra ?? source;
        var target = new WriteableBitmap(new PixelSize(bitmap.Width, bitmap.Height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Premul);
        using var fb = target.Lock();
        CopyRows(bitmap.GetPixels(), bitmap.RowBytes, fb.Address, fb.RowBytes, bitmap.Width * 4, bitmap.Height);
        return target;
    }

    /// <summary>A BGRA frame (LibVLC "RV32") into an existing bitmap of the same size.</summary>
    public static void CopyFrame(byte[] frame, int width, int height, WriteableBitmap target)
    {
        using var fb = target.Lock();
        var handle = GCHandle.Alloc(frame, GCHandleType.Pinned);
        try
        {
            CopyRows(handle.AddrOfPinnedObject(), width * 4, fb.Address, fb.RowBytes, width * 4, height);
        }
        finally
        {
            handle.Free();
        }
    }

    public static WriteableBitmap NewFrame(int width, int height) =>
        new(new PixelSize(width, height), new Vector(96, 96), PixelFormat.Bgra8888, AlphaFormat.Opaque);

    private static unsafe void CopyRows(IntPtr src, int srcStride, IntPtr dst, int dstStride, int rowBytes, int rows)
    {
        for (var y = 0; y < rows; y++)
        {
            Buffer.MemoryCopy(
                (byte*)src + (long)y * srcStride,
                (byte*)dst + (long)y * dstStride,
                dstStride,
                rowBytes);
        }
    }
}
