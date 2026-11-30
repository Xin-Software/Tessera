# How five websites lay out in Tessera

On 21 November 2026 I opened five public pages in headless Chromium 158 and the Release build of `Tessera.Examples.Browser`. **Loading linked CSS and supporting common width breakpoints would make the biggest immediate difference.** On MDN these two changes were enough to bring the opening paragraph into the first terminal viewport. Basic table rows and compact inline controls would address the most conspicuous remaining problems on Hacker News and Google.

Chromium had a 960 × 608 CSS-pixel viewport. Tessera ran in a 120 × 40 pseudo-terminal. Its address and status bars leave 120 × 38 content cells, also 960 × 608 at Tessera’s 8 × 16 mapping. The figures pair Chromium screenshots with reconstructions of Tessera’s emitted ANSI cells and truecolor output, excluding the browser bars. Terminal glyph appearance and default colors depend on the user’s font and theme. Row numbers below are one-based content rows. This audit covers initial layout at one width, with additional controls where clients received different content.

## Renderer update

I repeated the four successful live navigations after implementing HTTP stylesheets, inclusive viewport breakpoints, inline boxes, shared table columns, and wrapping float groups. At the same 120-column width:

| Page | Earlier capture | Updated capture |
| --- | --- | --- |
| MDN | Navigation filled the screen | Article heading on row 10 and opening paragraph on row 27 |
| Hacker News | 11 story titles, with ranks above the headlines | 18 titles, with each rank beside its headline and the table’s authored background colors visible |
| Google’s simpler homepage | Two full-width submit buttons on separate lines | Both submit buttons share row 20 at their content widths |
| Python.org | Six network links on six rows, search field on row 32 | All six links on row 6, search field on row 18 |

The original comparisons and investigation follow below. The updated captures use the live URLs, so time-dependent content such as story scores can differ. Wikipedia’s positioning and the live HTTP 403 were outside this implementation. [Before-and-after terminal captures](renderer-update.png)

## MDN — navigation displaces the article

Chromium showed the article heading at x=288, y=185, the contents sidebar, and the opening paragraph. Tessera spent all 38 rows on skip links and navigation groups, including “HTML reference” and “HTML guides”. The saved Chromium and .NET responses were byte-identical. The remote HTML path only configures AngleSharp’s stylesheet resource loader for local files. As a result the web document misses the linked rules that hide the closed navigation. [Live article](https://developer.mozilla.org/en-US/docs/Web/HTML/Reference/Elements/a) · [Side by side](mdn.png) · [Stylesheet loader](../../src/Tessera.Html/HtmlTerminalRenderer.cs)

| Controlled Tessera replay at the same width | Article heading | Opening paragraph |
| --- | --- | --- |
| Original response with linked stylesheets | Below row 38 | Below row 38 |
| Same page with the 18 linked stylesheets supplied inline | Row 35 | Below row 38 |
| Same inline sheets, with two occurrences of `(width <= 1044px)` expressed as `(max-width: 1044px)` | Row 10 | Row 27 |

The first change removed the menu descriptions. The second collapsed the navigation tabs. A separate two-rule fixture confirmed that Tessera honors the older max-width expression and misses the equivalent range expression. Disabling JavaScript in Chromium still left the article heading at y=185 with the stylesheets present. This is a practical reading improvement within the existing renderer. [Tessera before and after the breakpoint change](mdn-breakpoint.png)

## Hacker News — a rank loses its row

Chromium placed the first rank and headline at y=42 and y=44 on the same visual line. Seventeen story titles began in its viewport. Tessera gave each rank a centered line of its own, followed by the headline and metadata. Eleven titles fit. Disabling the external sheet in Chromium still left rank and title side by side. The HTML table itself supplies the relationship. Tessera maps table rows and cells to its default vertical layout. [Live page](https://news.ycombinator.com/) · [Side by side](hn.png) · [Display mapping](../../src/Tessera.Html/ElementStyle.cs)

A useful first table implementation would share column widths across rows, let short rank or icon columns take their content width, and wrap the headline in the remaining cells. Handle the common `colspan` used by metadata rows. A fixture with two ranks, one long title and a spanning metadata row would test the reading order at narrow and wide terminal sizes.

## Python.org — six navigation links consume six lines

Chromium put the six network links in one horizontal strip and the search field at y=90. Its viewport reached the homepage introduction. Tessera showed a no-script notice, six stacked links and the ASCII logo before the search field on row 32. Disabling linked stylesheets in the live Chromium document moved search to y=474. Supplying the four sheets inline to Tessera removed the “Close” link, but the six links still stacked. The site uses floated list items with widths of roughly one sixth each. Tessera reads flex and grid declarations but does not arrange floats. The notice is a real element in the delivered HTML (`div#nojs`), and the page starts with an `html.no-js` class. Tessera keeps that initial state. [Live page](https://www.python.org/) · [Side by side](python.png) · [Style mapping](../../src/Tessera.Html/ElementStyle.cs) · [Render device](../../src/Tessera.Html/HtmlTerminalRenderer.cs)

A modest follow-up would lay out consecutive same-direction floated siblings as a wrapping row, honoring explicit widths and `clear` before the next block. Test it on navigation lists first. Text wrapping around floated images has different requirements and can be deferred.

## Google — compare the same form before blaming layout

Fresh Chromium showed a consent dialog. Tessera received a simpler homepage containing a single-line search input and two submit inputs. I replayed the HTML returned to .NET in Chromium with JavaScript disabled. In that control the buttons were 112 and 128 pixels wide, both at y=278. Tessera drew each button almost 120 cells wide on a separate row. The field and logo were also left of their positions in the matched Chromium capture. The missing consent dialog by itself tells us nothing about Tessera’s geometry. [Live page](https://www.google.com/) · [Live Chromium capture](google-live.png) · [Matched form comparison](google.png)

The buttons are inside adjacent inline wrappers in one table cell. Tessera classifies `inline-block` as a separate box. Building that box flushes the current text line, and the default column layout stretches it. Two adjacent submit inputs in a bare fixture reproduced the stacking without any Google code or stylesheet. Give inline controls intrinsic cell widths and let them share a line with surrounding text, wrapping as units when space runs out. Preserve each control’s focus target and explicit CSS width. [Inline classification](../../src/Tessera.Html/ElementStyle.cs) · [Paragraph flush](../../src/Tessera.Html/HtmlTreeBuilder.cs) · [Default stretch](../../src/Tessera.Core/Layout/Linear/LinearLayout.cs)

## Wikipedia — distinguish access failure from positioning

Chromium received HTTP 200. The live Tessera browser and a separate default .NET HTTP client both received HTTP 403, so there was no live Tessera page to assess. For the layout comparison I replayed Chromium’s saved HTML through a local HTTP endpoint, redirecting relative asset requests to the original site. The reason for the 403 was not established. [Live page](https://www.wikipedia.org/) · [Live Chromium and labeled Tessera replay](wiki.png) · [HTTP handling](../../demos/Tessera.Examples.Browser/Browser.cs)

Chromium positioned the English and Japanese language groups side by side at y=138, using absolute positioning around the globe. A fundraising panel covered part of the live view. Tessera replayed the ten groups in a single column, with the focused search control on the last visible row. The portal’s styles were embedded. Tessera does not map `position`, `top`, `left`, or `right` into its layout, and its browser reveals an initially focused control. A reduced positioning fixture also ignored the opposing offsets. These observations explain the language layout; the replay does not establish why individual assets were absent. [Consumed CSS properties](../../src/Tessera.Html/ElementStyle.cs) · [Initial focus reveal](../../demos/Tessera.Examples.Browser/Browser.cs)

The language list remains readable. I would defer full absolute positioning, overlapping panels and exact globe placement. If positioning becomes important on more pages, start with fixed-size children anchored inside an explicitly sized parent and check that search stays reachable at small terminal widths.

## Suggested implementation order

1. **Remote stylesheets and width breakpoints.** Reuse the browser’s HTTP client, resolve stylesheet URLs against the document base, preserve stylesheet order and media conditions, and bound downloads. For the MDN acceptance case, the closed menu should leave the article introduction visible at 120 columns. Recheck media conditions on resize.
2. **Inline controls and table rows.** These preserve relationships users act on. Test adjacent submit buttons at two widths and a ranked table with a wrapped headline. Both failures reproduced independently of the source websites.
3. **Common floated navigation.** Check whether a limited implementation recovers the Python.org navigation after linked CSS works. Reassess absolute positioning against more sites before taking on overlapping regions.
