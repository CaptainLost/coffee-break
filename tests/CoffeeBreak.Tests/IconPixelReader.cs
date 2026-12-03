using System.Runtime.InteropServices;

namespace CoffeeBreak.Tests;

internal static class IconPixelReader
{
    private const uint DibRgbColors = 0;

    [StructLayout(LayoutKind.Sequential)]
    private struct IconInfo
    {
        public int IsIcon;
        public uint HotspotX;
        public uint HotspotY;
        public nint MaskBitmap;
        public nint ColorBitmap;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ColorsUsed;
        public uint ColorsImportant;
        public uint ColorTableSlot1;
        public uint ColorTableSlot2;
        public uint ColorTableSlot3;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetIconInfo(nint icon, out IconInfo info);

    [DllImport("user32.dll")]
    private static extern nint GetDC(nint window);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(nint window, nint deviceContext);

    [DllImport("gdi32.dll")]
    private static extern int GetDIBits(nint deviceContext, nint bitmap, uint startScan, uint scanLines, [Out] uint[] bits, ref BitmapInfoHeader info, uint usage);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(nint gdiObject);

    public static uint[] ReadArgbPixels(nint icon, int sizeInPixels)
    {
        Assert.True(GetIconInfo(icon, out var info));
        var screen = GetDC(0);
        try
        {
            var header = new BitmapInfoHeader
            {
                Size = 40,
                Width = sizeInPixels,
                Height = -sizeInPixels,
                Planes = 1,
                BitCount = 32,
            };
            var pixels = new uint[sizeInPixels * sizeInPixels];
            Assert.Equal(sizeInPixels, GetDIBits(screen, info.ColorBitmap, 0, (uint)sizeInPixels, pixels, ref header, DibRgbColors));
            return pixels;
        }
        finally
        {
            ReleaseDC(0, screen);
            DeleteObject(info.ColorBitmap);
            DeleteObject(info.MaskBitmap);
        }
    }
}
