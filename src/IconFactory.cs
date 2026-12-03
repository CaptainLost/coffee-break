using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace CoffeeBreak;

internal static class IconFactory
{
    private const float DesignGridSize = 32f;

    private static readonly Color OffColor = Color.FromArgb(150, 150, 150);
    private static readonly Color KeepSystemAwakeColor = Color.FromArgb(214, 140, 60);
    private static readonly Color KeepSystemAndDisplayAwakeColor = Color.FromArgb(255, 145, 0);

    [DllImport("user32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr handle);

    public static Icon CreateCupIcon(KeepAwakeMode mode, int sizeInPixels)
    {
        using var bitmap = new Bitmap(sizeInPixels, sizeInPixels, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.Clear(Color.Transparent);
            g.ScaleTransform(sizeInPixels / DesignGridSize, sizeInPixels / DesignGridSize);
            DrawCup(g, mode);
        }

        var unmanagedIconHandle = bitmap.GetHicon();
        try
        {
            using var borrowedIcon = Icon.FromHandle(unmanagedIconHandle);
            return (Icon)borrowedIcon.Clone();
        }
        finally
        {
            DestroyIcon(unmanagedIconHandle);
        }
    }

    private static void DrawCup(Graphics g, KeepAwakeMode mode)
    {
        var color = mode switch
        {
            KeepAwakeMode.KeepSystemAwake => KeepSystemAwakeColor,
            KeepAwakeMode.KeepSystemAndDisplayAwake => KeepSystemAndDisplayAwakeColor,
            _ => OffColor,
        };

        using var cupBody = CupBodyPath(left: 3, top: 12, width: 20, height: 17, bottomCornerRadius: 6);
        using var outlinePen = new Pen(color, 3f) { LineJoin = LineJoin.Round, StartCap = LineCap.Round, EndCap = LineCap.Round };

        g.DrawArc(outlinePen, 18.5f, 14.5f, 10f, 9f, -90f, 180f);

        if (mode == KeepAwakeMode.Off)
        {
            g.DrawPath(outlinePen, cupBody);
        }
        else
        {
            using var coffeeBrush = new SolidBrush(color);
            g.FillPath(coffeeBrush, cupBody);
        }

        if (mode == KeepAwakeMode.KeepSystemAndDisplayAwake)
            DrawSteam(g, color);
    }

    private static void DrawSteam(Graphics g, Color color)
    {
        using var steamPen = new Pen(color, 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        foreach (var x in new[] { 7.5f, 13f, 18.5f })
            g.DrawBezier(steamPen, x, 9.5f, x - 2.5f, 7f, x + 2.5f, 4.5f, x, 1.5f);
    }

    private static GraphicsPath CupBodyPath(float left, float top, float width, float height, float bottomCornerRadius)
    {
        var diameter = bottomCornerRadius * 2;
        var path = new GraphicsPath();
        path.AddLine(left, top, left + width, top);
        path.AddArc(left + width - diameter, top + height - diameter, diameter, diameter, 0, 90);
        path.AddArc(left, top + height - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
