# Blazor log viewer

This example shows component state, events, and periodic updates in a terminal.

Run it from the repository root:

```sh
dotnet run --project examples/Tessera.Examples.LogViewer
```

Use a terminal with at least 60 columns and 16 rows.
The view adapts to terminal resize.
Press Tab to move between controls.
Press Enter to activate a button.
Press Escape to exit.

The viewer generates a sample entry every second.
Select Generate to add an entry immediately.
Select Severity to cycle through All, Info, Warning, and Error.
Type in Text to filter messages without regard to letter case.
Both filters apply together.
Generation continues while filters are active.
Select Older or Newer to navigate matching entries.
The viewer stores at most 100 entries and discards the oldest entry first.
All entries remain in memory and disappear when the application exits.
