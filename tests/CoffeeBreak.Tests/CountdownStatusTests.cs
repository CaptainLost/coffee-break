namespace CoffeeBreak.Tests;

public sealed class CountdownStatusTests
{
    [Fact]
    public void Same_day_end_shows_the_time()
    {
        var status = new CountdownStatus(new TimeSpan(0, 42, 40), new DateTime(2026, 12, 3, 17, 35, 40), new DateTime(2026, 12, 3, 16, 53, 0));

        Assert.Equal("Ends at 17:35", status.EndsAtText);
    }

    [Fact]
    public void Next_day_end_says_tomorrow()
    {
        var status = new CountdownStatus(new TimeSpan(2, 25, 0), new DateTime(2026, 12, 4, 1, 35, 0), new DateTime(2026, 12, 3, 23, 10, 0));

        Assert.Equal("Ends tomorrow at 01:35", status.EndsAtText);
    }

    [Fact]
    public void Remaining_text_uses_hours_minutes_seconds()
    {
        var status = new CountdownStatus(new TimeSpan(0, 42, 17), new DateTime(2026, 12, 3, 17, 35, 0), new DateTime(2026, 12, 3, 16, 52, 43));

        Assert.Equal("Remaining: 0:42:17", status.RemainingText);
    }
}
