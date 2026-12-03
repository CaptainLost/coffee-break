namespace CoffeeBreak.Tests;

public sealed class CountdownTests
{
    private long _nowMilliseconds = 1_000_000;

    private Countdown CreateCountdown() => new(() => _nowMilliseconds);

    private void AdvanceBy(TimeSpan elapsed) => _nowMilliseconds += (long)elapsed.TotalMilliseconds;

    [Fact]
    public void Not_started_countdown_has_no_remaining_time()
    {
        var countdown = CreateCountdown();

        Assert.False(countdown.IsRunning);
        Assert.Null(countdown.Remaining);
        Assert.False(countdown.HasElapsed);
    }

    [Fact]
    public void Remaining_time_decreases_as_the_clock_advances()
    {
        var countdown = CreateCountdown();
        countdown.Start(TimeSpan.FromMinutes(30));

        AdvanceBy(TimeSpan.FromMinutes(10));

        Assert.Equal(TimeSpan.FromMinutes(20), countdown.Remaining);
        Assert.False(countdown.HasElapsed);
    }

    [Fact]
    public void Countdown_elapses_at_the_deadline_and_never_goes_negative()
    {
        var countdown = CreateCountdown();
        countdown.Start(TimeSpan.FromMinutes(15));

        AdvanceBy(TimeSpan.FromMinutes(40));

        Assert.True(countdown.HasElapsed);
        Assert.Equal(TimeSpan.Zero, countdown.Remaining);
    }

    [Fact]
    public void Restarting_replaces_the_previous_deadline()
    {
        var countdown = CreateCountdown();
        countdown.Start(TimeSpan.FromMinutes(15));
        AdvanceBy(TimeSpan.FromMinutes(10));

        countdown.Start(TimeSpan.FromHours(1));

        Assert.Equal(TimeSpan.FromHours(1), countdown.Remaining);
    }

    [Fact]
    public void Stopping_clears_the_countdown()
    {
        var countdown = CreateCountdown();
        countdown.Start(TimeSpan.FromMinutes(15));

        countdown.Stop();

        Assert.False(countdown.IsRunning);
        Assert.Null(countdown.Remaining);
    }

    [Theory]
    [InlineData(0, 5, 9, "0:05:09")]
    [InlineData(8, 0, 0, "8:00:00")]
    [InlineData(25, 30, 0, "25:30:00")]
    public void Remaining_time_is_formatted_with_total_hours(int hours, int minutes, int seconds, string expected)
    {
        Assert.Equal(expected, Countdown.FormatAsHoursMinutesSeconds(new TimeSpan(hours, minutes, seconds)));
    }
}
