# Task manager

This example shows shared scoped state and routed Razor views in a terminal application.
The task list stays in memory for the current terminal session.

Run the example from the repository root in an interactive terminal:

```sh
dotnet run --project examples/Tessera.Examples.Blazor
```

Press Tab to move focus between controls.
Type a title and press Enter to add a task.
Press Space on a checkbox to toggle completion.
Press Enter on Remove to delete a task.
Follow the About link to open the second view with the shared completion count.
Press Esc to exit.
