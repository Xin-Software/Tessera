# Demos

The `demos/` directory contains larger showcases of Tessera. Run commands from the repository root with the .NET 10 SDK.

## Desktui terminal desktop

Desktui is a keyboard-driven tiling window manager. Use arrow keys and Enter in the launcher, or press an app function key. At 80 × 24, two apps fit side by side.

```sh
dotnet run --project demos/Tessera.Demo.Desktui -- /var/log
```

F1 opens Files. F2 opens Processes. F3 opens Terminal. F4 shows the desktop. F5 maximizes or restores a tile. F6 minimizes a tile. F7 opens Notepad. F8 changes tile focus. Shift+F8 swaps tiles. F10 quits.

Terminal requires Unix and `tmux` on PATH. Files and Processes do not require `tmux`. Shells run with the permissions of the account that launched Desktui.

### Register a desktop app

`Tessera.Desktui` contains the window manager and terminal host. `Tessera.Demo.Desktui` supplies optional apps. Reference `demos/Tessera.Desktui/Tessera.Desktui.csproj` from a .NET 10 Razor executable.

```csharp
var clock = DesktopApp.Create<Clock>("clock", "Clock", ConsoleKey.F9);
await DesktopHost.RunAsync(Environment.CurrentDirectory, [clock]);
```

An app can read focus and available space through the cascading `AppWindow` parameter. `AppRuntime` provides per-session resources, raw keyboard input, visible-tile updates, and shutdown handling.

## Terminal browser

Run the single-tab browser in an interactive terminal. It starts on a bundled page. Pass a local path or HTTP(S) URL to open a document.

```sh
dotnet run --project demos/Tessera.Examples.Browser
dotnet run --project demos/Tessera.Examples.Browser -- https://example.org/
```

Use Ctrl+L or F2 to enter an address. Tab moves focus. Enter follows links and submits forms. Alt+Left or F7 goes back in history. Alt+Right or F8 goes forward. F5 reloads. Esc quits.

The browser retains the current DOM through edits, scrolling, resizing, and same-page jumps. It loads linked HTTP(S) stylesheets and local stylesheets. GET forms navigate to their action URL. POST and JavaScript actions are outside this demo's scope.

The browser also includes a CSS loading animation, modal dialog, and color wheel. Open the loading page directly with this command:

```sh
dotnet run --project demos/Tessera.Examples.Browser -- demos/Tessera.Examples.Browser/Pages/loading.html
```

## HTML viewer

Run the HTML viewer with its bundled page or pass a local file path.

```sh
dotnet run --project demos/Tessera.Examples.HtmlAnsiTerminal
dotnet run --project demos/Tessera.Examples.HtmlAnsiTerminal -- path/to/page.html
```

Use Tab to move focus. Esc exits. Use `--text` for a plain-text snapshot. Redirected input or output also selects snapshot mode. Pass `-` to read HTML from standard input.

```sh
echo '<h1>Hello, Tessera</h1>' | dotnet run --project demos/Tessera.Examples.HtmlAnsiTerminal -- -
```

## Matrix rain

The Matrix demo draws falling columns of letters and digits directly into a `CellBuffer` and presents each frame with `AnsiTerminalDriver`, without HTML. It adapts to the terminal size. Press Ctrl+C to exit.

```sh
dotnet run --project demos/Tessera.Demos.Matrix
```

## Frame loop demo

`Tessera.Demos.Demo1` wires up `FrameLoop`, `FramePipeline`, dependency injection, and an `ICanvasPainter` without HTML. It animates a marker and displays live input and viewport state. Press Space to toggle animation, arrow keys to move the marker, and Esc or Q to quit.

```sh
dotnet run --project demos/Tessera.Demos.Demo1
```
