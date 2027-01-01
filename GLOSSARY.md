# Tessera

Tessera renders interactive user interfaces in terminal cells. It supports native node trees, HTML documents, and Blazor applications.

## Language

### UI structure and layout

**Node**:
A retained unit of a Tessera interface with its own identity, properties, and place in a hierarchy.
_Avoid_: Use of element or component to mean a Tessera node.

**Node graph**:
The owner of a set of nodes and their parent-child relationships.

**Property rule**:
A conditional change to a node's base properties. The condition can depend on node state or shared context.

**Layout box**:
The space assigned to a node during layout. Its content bounds define the area available inside the border and padding.

**Grid track**:
A grid track is one row or column of a grid. Its size can use a cell count, a length, a fraction or automatic sizing.

**Measure**:
The layout phase that determines how much space content needs under size constraints.

**Arrange**:
The layout phase that assigns positions and sizes to boxes.

**Viewport**:
The visible area of the interface, measured in terminal columns and rows. A scrollable document can extend beyond this area.
_Avoid_: Use of screen or document to mean viewport.

### Drawing and display

**Render tree**:
A renderable hierarchy with one root node and an order relative to other trees in a scene.

**Render scene**:
A collection of render trees whose output combines into one view.

**Canvas**:
A node content area for custom drawing operations such as filling a background or writing text.

**Cell**:
One position in the terminal grid. Its content includes a Unicode scalar and can include foreground color, background color, and text style.
_Avoid_: Use of character or pixel to mean cell.

**Cell buffer**:
A rectangular grid of cells that holds drawing output.

**Layer**:
A cell buffer with a position in the drawing order. An opaque background can cover content in lower layers.

**Frame**:
The cell output for one update of the terminal view.

**Frame loop**:
The part of Tessera that waits for and starts each frame loop iteration.

**Frame loop iteration**:
One pass through the frame loop. It can process input or run updates without producing a frame.

**Frame pipeline**:
The ordered stages that carry out the work of a frame loop iteration. The pipeline can skip stages when an iteration does not need them.

**Presentation**:
The step that sends a rendered frame to the display.

**Invalidation**:
A request to refresh layout, drawing, or presentation after a change.

**Wake**:
A signal that asks the frame loop to run an iteration.

### Sessions and interaction

**Input event**:
An event the frame pipeline receives for dispatch, such as a key press or a terminal resize.

**Event routing**:
The rule that selects which nodes can receive an input event at dispatch time.

**Target node**:
The node that event routing selects as the starting point for direct or bubbling delivery.

**Bubbling**:
Event delivery that starts at the target node and proceeds through its ancestors, one parent at a time.

**Stop propagation**:
End delivery of the current event, including delivery to later handlers on the same node.

**HTML session**:
A live terminal view of an HTML document. The document keeps its identity and interactive state across renders and resizes.

**Blazor session**:
A running Blazor application instance whose component output updates a live HTML document for terminal display.

**Keyboard focus**:
The state that identifies the current target for keyboard input. The target can be a native node or an HTML element.

**Modal dialog**:
An HTML dialog above the page that confines keyboard focus to itself while it is the topmost modal.

### Desktui

**Desktop app**:
An application registered with the Desktui shell and available from its launcher.

**Work area**:
The part of the desktop available for app windows.

**Tile**:
The rectangle assigned to a visible app window within the work area.

**Tile page**:
A group of app tiles shown together when the work area needs multiple groups to display the open apps.
_Avoid_: Use of page alone when an HTML page is also in scope.
