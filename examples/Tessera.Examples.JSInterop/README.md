# Color palette builder

Learn how a Blazor component uses a JavaScript module to update terminal content.

Run the example from the repository root:

```sh
dotnet run --project examples/Tessera.Examples.JSInterop
```

Use a terminal with at least 60 columns and 24 rows.
Resize the terminal as needed.
Use Tab and Shift+Tab to move between controls.
Enter a three- or six-digit hexadecimal color and press Enter to add it.
The leading `#` is optional.
JavaScript validates the input and paints the preview.
The preview shows the selected hex code and its RGB values.
Select a palette button to restore that color.
Select its Remove button to remove it.
Removing the selected color clears the preview.
The palette stays in memory until the application exits.
Press Escape to exit.

## JavaScript tests

Run the swatch tests from the repository root with Node.js 24 or later:

```sh
node --test examples/Tessera.Examples.JSInterop/swatch.test.mjs
```

These tests do not start the .NET example.
