using Windows.Win32;
using Windows.Win32.Graphics.Gdi;
using Windows.Win32.Graphics.GdiPlus;
using Windows.Win32.UI.WindowsAndMessaging;

namespace CoffeeBreak;

internal static unsafe class CupIconRenderer
{
    private const float DesignGridSize = 32f;
    private const int PixelFormat32bppArgb = 0x0026200A;
    private const uint ImageLockModeRead = 1;
    private const uint TransparentColor = 0x00000000;
    private const uint UncompressedRgb = 0;

    private const uint OffColor = 0xFF969696;
    private const uint KeepSystemAwakeColor = 0xFFD68C3C;
    private const uint KeepSystemAndDisplayAwakeColor = 0xFFFF9100;

    private const float OutlineWidth = 3f;
    private const float SteamWidth = 2.2f;

    public static uint[] RenderArgbPixels(KeepAwakeMode mode, int sizeInPixels)
    {
        var bitmap = RenderBitmap(mode, sizeInPixels);
        try
        {
            return ReadPixels(bitmap, sizeInPixels);
        }
        finally
        {
            PInvoke.GdipDisposeImage((GpImage*)bitmap);
        }
    }

    public static NativeIcon CreateIcon(KeepAwakeMode mode, int sizeInPixels)
    {
        var pixels = RenderArgbPixels(mode, sizeInPixels);

        var colorFormat = new BITMAPINFO
        {
            bmiHeader = new BITMAPINFOHEADER
            {
                biSize = (uint)sizeof(BITMAPINFOHEADER),
                biWidth = sizeInPixels,
                biHeight = -sizeInPixels,
                biPlanes = 1,
                biBitCount = 32,
                biCompression = UncompressedRgb,
            },
        };

        void* colorBits;
        var colorBitmap = PInvoke.CreateDIBSection(default, &colorFormat, DIB_USAGE.DIB_RGB_COLORS, &colorBits, default, 0);
        if (colorBitmap.IsNull)
            throw new InvalidOperationException("Could not create the icon color bitmap.");

        var maskBitmap = PInvoke.CreateBitmap(sizeInPixels, sizeInPixels, 1, 1, null);
        try
        {
            if (maskBitmap.IsNull)
                throw new InvalidOperationException("Could not create the icon mask bitmap.");

            pixels.AsSpan().CopyTo(new Span<uint>(colorBits, pixels.Length));

            var iconParts = new ICONINFO { fIcon = true, hbmMask = maskBitmap, hbmColor = colorBitmap };
            var icon = PInvoke.CreateIconIndirect(&iconParts);
            if (icon.IsNull)
                throw new InvalidOperationException("Could not create the tray icon.");

            return new NativeIcon(icon);
        }
        finally
        {
            PInvoke.DeleteObject(colorBitmap);
            if (!maskBitmap.IsNull)
                PInvoke.DeleteObject(maskBitmap);
        }
    }

    private static GpBitmap* RenderBitmap(KeepAwakeMode mode, int sizeInPixels)
    {
        GdiPlus.EnsureStarted();

        GpBitmap* bitmap;
        GdiPlus.ThrowIfFailed(
            PInvoke.GdipCreateBitmapFromScan0(sizeInPixels, sizeInPixels, 0, PixelFormat32bppArgb, null, &bitmap),
            "bitmap creation");

        GpGraphics* graphics = null;
        var rendered = false;
        try
        {
            GdiPlus.ThrowIfFailed(PInvoke.GdipGetImageGraphicsContext((GpImage*)bitmap, &graphics), "graphics creation");
            GdiPlus.ThrowIfFailed(PInvoke.GdipSetSmoothingMode(graphics, SmoothingMode.SmoothingModeAntiAlias), "smoothing setup");
            GdiPlus.ThrowIfFailed(PInvoke.GdipSetPixelOffsetMode(graphics, PixelOffsetMode.PixelOffsetModeHighQuality), "pixel offset setup");
            GdiPlus.ThrowIfFailed(PInvoke.GdipGraphicsClear(graphics, TransparentColor), "clear");

            var scale = sizeInPixels / DesignGridSize;
            GdiPlus.ThrowIfFailed(PInvoke.GdipScaleWorldTransform(graphics, scale, scale, MatrixOrder.MatrixOrderPrepend), "scaling");

            DrawCup(graphics, mode);
            rendered = true;
            return bitmap;
        }
        finally
        {
            if (graphics is not null)
                PInvoke.GdipDeleteGraphics(graphics);

            if (!rendered)
                PInvoke.GdipDisposeImage((GpImage*)bitmap);
        }
    }

    private static void DrawCup(GpGraphics* graphics, KeepAwakeMode mode)
    {
        var color = mode switch
        {
            KeepAwakeMode.KeepSystemAwake => KeepSystemAwakeColor,
            KeepAwakeMode.KeepSystemAndDisplayAwake => KeepSystemAndDisplayAwakeColor,
            _ => OffColor,
        };

        var outlinePen = CreateRoundPen(color, OutlineWidth);
        try
        {
            GdiPlus.ThrowIfFailed(PInvoke.GdipDrawArc(graphics, outlinePen, 18.5f, 14.5f, 10f, 9f, -90f, 180f), "handle drawing");
            DrawCupBody(graphics, outlinePen, color, filled: mode != KeepAwakeMode.Off);
        }
        finally
        {
            PInvoke.GdipDeletePen(outlinePen);
        }

        if (mode == KeepAwakeMode.KeepSystemAndDisplayAwake)
            DrawSteam(graphics, color);
    }

    private static void DrawCupBody(GpGraphics* graphics, GpPen* outlinePen, uint color, bool filled)
    {
        var cupBody = CreateCupBodyPath(left: 3, top: 12, width: 20, height: 17, bottomCornerRadius: 6);
        try
        {
            if (filled)
                FillPath(graphics, cupBody, color);
            else
                GdiPlus.ThrowIfFailed(PInvoke.GdipDrawPath(graphics, outlinePen, cupBody), "cup outline drawing");
        }
        finally
        {
            PInvoke.GdipDeletePath(cupBody);
        }
    }

    private static void FillPath(GpGraphics* graphics, GpPath* path, uint color)
    {
        GpSolidFill* brush;
        GdiPlus.ThrowIfFailed(PInvoke.GdipCreateSolidFill(color, &brush), "brush creation");
        try
        {
            GdiPlus.ThrowIfFailed(PInvoke.GdipFillPath(graphics, (GpBrush*)brush, path), "cup filling");
        }
        finally
        {
            PInvoke.GdipDeleteBrush((GpBrush*)brush);
        }
    }

    private static void DrawSteam(GpGraphics* graphics, uint color)
    {
        var steamPen = CreateRoundPen(color, SteamWidth);
        try
        {
            foreach (var x in (ReadOnlySpan<float>)[7.5f, 13f, 18.5f])
            {
                GdiPlus.ThrowIfFailed(
                    PInvoke.GdipDrawBezier(graphics, steamPen, x, 9.5f, x - 2.5f, 7f, x + 2.5f, 4.5f, x, 1.5f),
                    "steam drawing");
            }
        }
        finally
        {
            PInvoke.GdipDeletePen(steamPen);
        }
    }

    private static GpPen* CreateRoundPen(uint color, float width)
    {
        GpPen* pen;
        GdiPlus.ThrowIfFailed(PInvoke.GdipCreatePen1(color, width, Unit.UnitWorld, &pen), "pen creation");
        PInvoke.GdipSetPenLineJoin(pen, LineJoin.LineJoinRound);
        PInvoke.GdipSetPenStartCap(pen, LineCap.LineCapRound);
        PInvoke.GdipSetPenEndCap(pen, LineCap.LineCapRound);
        return pen;
    }

    private static GpPath* CreateCupBodyPath(float left, float top, float width, float height, float bottomCornerRadius)
    {
        var diameter = bottomCornerRadius * 2;

        GpPath* path;
        GdiPlus.ThrowIfFailed(PInvoke.GdipCreatePath(FillMode.FillModeAlternate, &path), "path creation");
        PInvoke.GdipAddPathLine(path, left, top, left + width, top);
        PInvoke.GdipAddPathArc(path, left + width - diameter, top + height - diameter, diameter, diameter, 0, 90);
        PInvoke.GdipAddPathArc(path, left, top + height - diameter, diameter, diameter, 90, 90);
        PInvoke.GdipClosePathFigure(path);
        return path;
    }

    private static uint[] ReadPixels(GpBitmap* bitmap, int sizeInPixels)
    {
        var area = new Rect { X = 0, Y = 0, Width = sizeInPixels, Height = sizeInPixels };
        BitmapData locked;
        GdiPlus.ThrowIfFailed(PInvoke.GdipBitmapLockBits(bitmap, &area, ImageLockModeRead, PixelFormat32bppArgb, &locked), "pixel locking");
        try
        {
            var pixels = new uint[sizeInPixels * sizeInPixels];
            for (var row = 0; row < sizeInPixels; row++)
            {
                var source = new ReadOnlySpan<uint>((byte*)locked.Scan0 + row * locked.Stride, sizeInPixels);
                source.CopyTo(pixels.AsSpan(row * sizeInPixels, sizeInPixels));
            }

            return pixels;
        }
        finally
        {
            PInvoke.GdipBitmapUnlockBits(bitmap, &locked);
        }
    }
}
