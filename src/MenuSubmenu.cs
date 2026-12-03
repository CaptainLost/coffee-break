namespace CoffeeBreak;

internal sealed record MenuSubmenu(string Text, IReadOnlyList<MenuEntry> Entries) : MenuEntry;
