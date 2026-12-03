namespace CoffeeBreak.Tests;

public sealed class TrayTooltipTests
{
    [Fact]
    public void Off_reads_off()
    {
        Assert.Equal("Coffee Break: off", TrayTooltip.Text(KeepAwakeMode.Off, null));
    }

    [Fact]
    public void Shows_the_mode_without_a_countdown()
    {
        Assert.Equal("Coffee Break: computer stays awake", TrayTooltip.Text(KeepAwakeMode.KeepSystemAwake, null));
    }

    [Fact]
    public void Appends_remaining_time_during_a_countdown()
    {
        var countdown = new CountdownStatus(new TimeSpan(1, 5, 9), new DateTime(2026, 12, 3, 17, 35, 0), new DateTime(2026, 12, 3, 16, 29, 51));

        var text = TrayTooltip.Text(KeepAwakeMode.KeepSystemAndDisplayAwake, countdown);

        Assert.Equal("Coffee Break: computer and display stay awake\nRemaining: 1:05:09 (ends at 17:35)", text);
    }
}
