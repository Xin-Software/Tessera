# MudBlazor experiment

This project runs MudBlazor components in a Tessera terminal session.
It is an experiment, not a compatibility guarantee.

Run it in an interactive terminal:

```sh
dotnet run --project experimental/Tessera.Experimental.MudBlazor
```

Press Tab to move focus and Enter to activate the button.
Press Escape to exit.

Render one frame without a terminal:

```sh
dotnet run --project experimental/Tessera.Experimental.MudBlazor -- --headless
```

Run the keyboard probe:

```sh
dotnet run --project experimental/Tessera.Experimental.MudBlazor -- --check
```

The project loads the stylesheet and attempts to import MudBlazor's JavaScript.
The stylesheet moves most controls outside the initial terminal viewport.
With the event listener bridge, the JavaScript import fails at `getComputedStyle`.
The Enter key activates the button, but Space does not activate the checkbox.
Other MudBlazor controls and browser integrations have not been verified.
