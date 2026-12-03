namespace CoffeeBreak;

internal static class KeepAwakeDurations
{
    public const int UnlimitedMinutes = 0;

    public static IReadOnlyList<(string Label, int Minutes)> Options { get; } =
    [
        ("Unlimited", UnlimitedMinutes),
        ("15 minutes", 15),
        ("30 minutes", 30),
        ("1 hour", 60),
        ("2 hours", 120),
        ("4 hours", 240),
        ("8 hours", 480),
    ];

    public static bool IsSupported(int minutes) => Options.Any(option => option.Minutes == minutes);
}
