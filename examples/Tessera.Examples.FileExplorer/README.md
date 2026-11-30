# Native file explorer

Learn how to dispatch keyboard and resize events to a native node.
The example draws the resulting state in a terminal cell buffer.
It uses colors and text styles to distinguish folders, selection, navigation, and errors.

Run it from the repository root with the .NET 10 SDK.

```sh
dotnet run --project examples/Tessera.Examples.FileExplorer -- /path/to/directory
```

The directory argument is optional. The default is the current directory.
Use a terminal with at least 60 columns and 8 rows.
Smaller terminals clip text and reduce the number of visible entries.

Type to filter names without regard to letter case.
Press Backspace to remove a filter character.
Use Up and Down to select entries. Use Home, End, Page Up, and Page Down for longer lists.
Press Enter to enter a selected directory. The filter clears when you change directories.
Press Backspace with an empty filter to go to the parent directory.
Press Ctrl+R to refresh the current directory. Press Escape to exit.
Files appear in the list, but Enter does not open them.
The explorer does not write files. It reports directory read errors and keeps the current view.
You can retry a failed directory or refresh after its contents change.
