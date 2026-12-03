namespace CoffeeBreak;

internal sealed record MenuCommand(string Text, TrayAction? Action, MenuMark Mark, bool IsMarked, bool Enabled) : MenuEntry;
