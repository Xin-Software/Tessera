# Example verification

These checks used interactive pseudo-terminals on 27 November 2026.
They complement the automated input and rendering tests.

| Application | Terminal checks |
| --- | --- |
| Native counter | Enter changed zero to one. Escape exited. |
| Native file explorer | Enter opened `.agents`. Escape exited. |
| Blazor counter | Tab and Enter changed zero to one. Escape exited. |
| Task manager | Input, resize from 80 × 24 to 40 × 16, and Escape worked. The cursor returned. The complete resized frame was not separately inspected. |
| Log viewer | Generation, filters, and Escape worked. |
| Dashboard | Pause, resume, and Escape worked. |
| Palette builder | Launch and Escape worked. Automated session tests cover palette edits. |
| Browser demo | Notebook and image navigation worked. Escape exited. |
| HTML viewer demo | Input and checkbox interaction worked. Escape exited. A text snapshot also passed. |

A separate controlling-terminal check confirmed redraw at 40 × 16 for all seven applications and both demos.
The harness terminated those processes afterward, so that check did not establish clean exit.
The separate interaction checks above observed exit.
Headless tests also exercise resize for the native counter, explorer, Blazor counter, log viewer, and dashboard.
