using Windows.Win32;
using Windows.Win32.Graphics.GdiPlus;

namespace CoffeeBreak;

internal static class GdiPlus
{
    private static readonly Lazy<nuint> SessionToken = new(Start);

    public static void EnsureStarted() => _ = SessionToken.Value;

    public static void ThrowIfFailed(Status status, string operation)
    {
        if (status != Status.Ok)
            throw new InvalidOperationException($"GDI+ {operation} failed with status {status}.");
    }

    private static unsafe nuint Start()
    {
        nuint token = 0;
        var input = new GdiplusStartupInput { GdiplusVersion = 1 };
        GdiplusStartupOutput output = default;
        ThrowIfFailed(PInvoke.GdiplusStartup(&token, &input, &output), "startup");
        return token;
    }
}
