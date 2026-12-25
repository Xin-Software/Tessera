# Tessera

Tessera renders HTML and CSS as cells in a terminal. It gives .NET applications a way to display structured, interactive content without a graphical window.

Use Tessera when you need a terminal interface built from familiar web content. You can render an HTML document, keep its DOM alive, handle keyboard input, resize the view, or build a native terminal UI with Tessera.Core.

## Preface
⚠️ This project is in active development. Some features may be incomplete or change without notice.

## Why Tessera

- Reuse HTML and CSS skills and markup in terminal applications.
- Keep a live document while users type, navigate, and resize the terminal.
- Use a cell buffer with foreground, background, and text style for terminal output.
- Choose a high-level HTML renderer or lower-level node, layout, and canvas APIs.
- Integrate with an ANSI terminal driver or host the rendering session yourself.
- Build interactive Razor applications with the Tessera.Blazor adapter.

Tessera targets .NET 10. The renderer arranges content for a cell viewport and clips content beyond its bounds. The host handles terminal input, URL navigation, and remote resource loading.

## Use the HTML renderer

Add a reference to `src/Tessera.Html/Tessera.Html.csproj` in a .NET 10 project.
Use `HtmlTerminalRenderer` to render a string or a local file.

```csharp
using Tessera.Html;

var renderer = new HtmlTerminalRenderer();
var frame = await renderer.RenderAsync(
    "<body style='margin:0'><strong style='color:#69c'>Ready</strong></body>",
    width: 40, height: 6);

Console.WriteLine(frame[0, 0].Rune); // R
```

Each cell exposes its Unicode scalar, foreground, background, and text style. Use `RenderFileAsync(path, width, height)` for a file with linked stylesheets. A project that references `Tessera.Drivers.AnsiTerminal` can pass the returned buffer to `AnsiTerminalDriver.RenderAsync`.

## Keep a document alive

Open one `HtmlTerminalSession` per terminal window. A session owns its DOM and browsing context. Resizing recalculates styles and layout while preserving element identities, listeners, values, and selection.

```csharp
using AngleSharp.Dom;
using AngleSharp.Html.Dom;
using Tessera.Html;

using var session = await new HtmlTerminalRenderer().OpenAsync(
    "<input id='name'><button>Edit name</button>", 80, 24);
var name = (IHtmlInputElement)session.Document.QuerySelector("#name")!;
session.Document.QuerySelector("button")!.AddEventListener("click", (_, _) => session.Focus(name));

session.Resize(48, 16);
var frame = session.Render();
```

Use `OpenFileAsync` for a local file and its stylesheets. Route terminal keys to `session.HandleKey`. Tab follows positive `tabindex` values, then document order. It skips hidden, disabled, and inert controls.

Enter activates a button or link. Space activates a button or checkbox. Text, search, telephone, URL, and password inputs support basic editing keys. Input events fire as values change. Subscribe to `session.FormSubmitted` to handle accepted form submissions.

Run DOM edits, input handling, resizing, and painting on the same host event loop. Subscribe to `Invalidated` to schedule frames after changes. Dispose the session when its window closes.

## HTML and CSS support

Tessera parses HTML with AngleSharp. It applies selector specificity and source order. It supports inclusive width and height media queries, and reevaluates them when the terminal resizes.

Supported layout includes text flow, box model properties, tables, floats, flex layouts, and grid layouts. CSS lengths can use cells, pixels, em, rem, and percentages. A cell represents 8 × 16 CSS pixels.

Each Unicode scalar uses one cell. Wide characters and combining sequences can differ from terminal display width. JavaScript execution is outside the HTML renderer's scope.

## Images

Tessera renders PNG, JPEG, BMP, and the first frame of GIF images as terminal glyphs. It samples image colors and brightness to choose glyphs and foreground colors. It supports local image files and base64 image data URLs.

For remote HTML, pass an `HttpClient` to `HtmlTerminalRenderer` and provide the document address. The session can then load remote stylesheets and images. Call `RefreshImagesAsync` after changing image sources in the live DOM.

## JavaScript event listeners

In `Tessera.Blazor` (see [Palette builder](EXAMPLES.md#palette-builder)), registered JavaScript modules can call `addEventListener` and `removeEventListener` on `window`, `document`, and wrapped elements. Registrations accept any event name. Listeners must be functions; objects with `handleEvent` are not supported. The terminal bridge delivers `keydown`, `keyup`, `focus`, `blur`, `focusin`, and `focusout`. It does not produce mouse, pointer, touch, or resize events for JavaScript listeners.

Listeners support capture, bubbling, `once`, and `passive`. The third argument can be a capture boolean or an options object. Removal matches the event name, callback identity, and capture flag. Duplicate registrations with the same identity are ignored. `AbortSignal` is not supported. A listener exception is logged and does not stop later listeners. Registrations belong to one session and are released when that session is disposed.

Event callbacks receive `type`, `target`, `currentTarget`, `defaultPrevented`, `preventDefault()`, and `stopPropagation()`. Keyboard callbacks also receive `key`, `ctrlKey`, `shiftKey`, `altKey`, and `metaKey`. Other browser event properties are not provided. Passive listeners cannot cancel an event. Cancellation only changes behavior for cancelable events.

Each terminal key press emits `keydown`, performs its default action unless canceled, and then emits an immediate synthetic `keyup`. The release event is emitted even when `keydown` is canceled. It targets the current focus after the default action, or the document body when focus is absent. It does not indicate a physical key release or hold duration. Terminal input does not provide those signals through `Console.ReadKey`.

A headless probe of the [local MudBlazor 9.14.0 experiment](experimental/Tessera.Experimental.MudBlazor/README.md) reached JavaScript initialization. The import then failed because `getComputedStyle` is not defined. Enter activated the button, but Space did not activate the checkbox. The stylesheet moved most controls outside the initial viewport. This probe does not establish general MudBlazor compatibility.

## Other APIs

Use `Tessera.Core` to build a terminal UI directly with nodes, layout, and canvas APIs. Use `Tessera.Blazor` to run Razor components in a terminal session. The repository includes [examples](EXAMPLES.md) and [demos](DEMOS.md) that show these APIs in use.

## Build

```sh
dotnet build Tessera.slnx -c Release
```

The solution contains the modular renderer, drivers, demos, and examples.


<span>&nbsp;</span>
<hr>
<span>&nbsp;</span>
<div align="center">
  <a href="https://xin.software"><img src="https://xin.software/brand/mark.webp" alt="Xin Software" height="32" valign="middle"></a>
</div>