# Native counter

Run `dotnet run --project examples/Tessera.Examples.NativeCounter` in an interactive terminal.
Use a terminal with at least 60 columns and 14 rows to see all controls.

Press Tab or Shift-Tab to focus Increment, Decrement, or Reset.
Press Enter or Space to activate the focused control.
Press Escape to exit.

The value starts at zero.
Increment adds one, Decrement subtracts one, and Reset returns the value to zero.
Resize the terminal to see the frame adapt to its viewport.

This example shows how native nodes receive keyboard events and render a changing value.
It uses Core row and column layouts, borders, padding, colors, and text styles.
The highlighted button shows the current keyboard focus.
It connects a node graph to the ANSI input and display drivers.
