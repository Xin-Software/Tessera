# Blazor dashboard

This example shows how Blazor components render changing measurements in a terminal.
A simulated source updates temperature and humidity each second.
The chart shows the last eight temperature readings.
All data stays in memory.

Run the example from the repository root:

```sh
dotnet run --project examples/Tessera.Examples.Dashboard
```

Use a terminal with at least 80 columns and 24 rows.
Press Tab to select the button.
Press Enter to pause or resume updates.
The displayed values and chart stay fixed while paused.
Press Esc to exit.
The layout adjusts when the terminal size changes.
Use Page Up and Page Down to scroll when the terminal is smaller.
