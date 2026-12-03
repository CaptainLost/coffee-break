namespace CoffeeBreak.Tests;

public sealed class CupIconRendererTests
{
    private const int Size = 32;

    private static uint PixelAt(uint[] pixels, int x, int y) => pixels[y * Size + x];

    private static uint Alpha(uint pixel) => pixel >> 24;

    private static uint Rgb(uint pixel) => pixel & 0xFFFFFF;

    [Fact]
    public void Filled_cup_has_the_mode_color_inside_the_body()
    {
        var pixels = CupIconRenderer.RenderArgbPixels(KeepAwakeMode.KeepSystemAwake, Size);

        var inside = PixelAt(pixels, 13, 22);

        Assert.Equal(0xFFu, Alpha(inside));
        Assert.Equal(0xD68C3Cu, Rgb(inside));
    }

    [Fact]
    public void Off_cup_is_hollow()
    {
        var pixels = CupIconRenderer.RenderArgbPixels(KeepAwakeMode.Off, Size);

        Assert.Equal(0u, Alpha(PixelAt(pixels, 13, 22)));
    }

    [Fact]
    public void Display_mode_draws_steam()
    {
        var pixels = CupIconRenderer.RenderArgbPixels(KeepAwakeMode.KeepSystemAndDisplayAwake, Size);

        Assert.True(Alpha(PixelAt(pixels, 13, 5)) > 0);
    }

    [Fact]
    public void Other_modes_draw_no_steam()
    {
        var offPixels = CupIconRenderer.RenderArgbPixels(KeepAwakeMode.Off, Size);
        var systemPixels = CupIconRenderer.RenderArgbPixels(KeepAwakeMode.KeepSystemAwake, Size);

        Assert.Equal(0u, Alpha(PixelAt(offPixels, 13, 5)));
        Assert.Equal(0u, Alpha(PixelAt(systemPixels, 13, 5)));
    }

    [Theory]
    [InlineData(16)]
    [InlineData(20)]
    [InlineData(24)]
    [InlineData(40)]
    public void Renders_the_requested_size(int size)
    {
        var pixels = CupIconRenderer.RenderArgbPixels(KeepAwakeMode.Off, size);

        Assert.Equal(size * size, pixels.Length);
    }

    [Fact]
    public void Creates_a_usable_icon_handle()
    {
        using var icon = CupIconRenderer.CreateIcon(KeepAwakeMode.KeepSystemAndDisplayAwake, 24);

        Assert.False(icon.Handle.IsNull);
    }

    [Fact]
    public void Icon_keeps_the_rendered_colors_on_soft_edges()
    {
        var rendered = CupIconRenderer.RenderArgbPixels(KeepAwakeMode.KeepSystemAndDisplayAwake, Size);
        using var icon = CupIconRenderer.CreateIcon(KeepAwakeMode.KeepSystemAndDisplayAwake, Size);

        var fromIcon = IconPixelReader.ReadArgbPixels(icon.Handle, Size);

        Assert.Equal(rendered, fromIcon);
    }
}
