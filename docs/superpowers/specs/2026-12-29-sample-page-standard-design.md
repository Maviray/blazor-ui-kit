# Sample page standard — Design

**Date:** 2026-12-29 · **Status:** approved 2026-12-30

## Intent

The sample app documents the library: each page explains a component and shows it in use. The pages were written at
different times and now all look somewhat different. The owner wants them standardized, so that they read as one set of
docs.

The owner chose to standardize the structure as well as the style: thin pages, such as Badge, get the parts they lack.

## Goals

- All 37 pages under `Pages/*/` share one look: title, sections, examples, code blocks and reference tables.
- Every component page follows the same order: intro, examples with their code, then the parameters.
- Parameter tables always match the components.
- The look is defined in one place, so a later change to it is one edit.

## Non-goals

- Changes to the library in `src/`. A library bug found on the way becomes an issue, not part of this work.
- New pages for components that have none, such as `MaviDatePicker`, `MaviCssGridTable`, `TopNavBar` and
  `MaviErrorHandler`.
  *2027-01-02: `MaviCssGridTable` got a page, because its only demo went with the home page's table.*
- New demos beyond what a thin page needs to show its component's main options.
- Syntax highlighting, copy buttons, search, a table of contents or a dark theme.
- Changes to routes or to the side menu. Two of its group badges show wrong counts (Base says 9 and has 7 pages, Inputs
  says 18 and has 14). They are reported to the owner, not fixed here.

## Anti-goals

These would make the work a failure even if it technically works:

- A demo that worked before stops working, or disappears without a stated reason.
- Documentation that sounds right but isn't. Every description is checked against the component's code.
- Pages that look alike but still carry their own copies of the markup, so they drift again.

## Constraints

What exists today, all under `samples/Maviray.Blazor.Components.Samples.Material.Client/`:

- **No shared pieces.** Every page carries its own markup. Across the 37 pages there are 9 styles of `h1`, 13 of `h2`
  and 16 of `pre`. `SamplePageBase.PRE_CSS` was meant for code blocks, but no page uses it.
- **Missing structure.** 12 pages have no `h1`: Line Icons, Progress, Spinners, Screen Sizes, Badge, Toastr, Radio
  Group, Dropdown Menu, Vertical Menu, Accordion, Card and Panels. Nine component pages have no parameter reference:
  Icon, Badge, Alert, Radio Group, Dropdown Menu, Vertical Menu, Accordion, Card and Panels.
- **Broken snippets.** Many multi-line snippets sit in a plain `<code>`, so their line breaks collapse. The Radio Group
  page shows its code in a dialog. Most snippets are escaped by hand (`&lt;`, `@@`); the Spinners and Wysiwyg Editor
  pages already use raw string literals.
- **Outdated tables.** The MultiSelect page's "Complete Parameter Reference" leaves out 20 of the 31 parameters the
  library defines for it, including `Label`, `Disabled` and `Required`. It lists `PlaceholderText`, which the component
  doesn't have, and so does one of the page's live demos.
- **Ignored parameters.** Some components inherit parameters that they never use. `MaviCard` ignores `Class` and
  `Style`; `MaviPanel` ignores `Id`, `Class` and `Style`; `MaviChip`, `MaviRadioGroup` and `MaviMenuVertical` ignore
  `Class`, `Style` and `Title`; `MaviLink` ignores `ChildContent`. There may be more.
- **Doc comments cover part of the API.** 139 of the library's 337 `[Parameter]` declarations have one, and the library
  doesn't produce an XML documentation file.
- **The plugin already documents the API.** `plugins/maviray-material/skills/maviray-blazor-components/references/`
  describes most components' parameters.
- **Rendering.** The app runs with `InteractiveWebAssembly` and prerenders, so pages run on both the server and the
  client.
- **CSS.** The client project runs its own Tailwind build over its `.razor` and `.cs` files, and the generated
  `maviray.showcase.client.min.css` is committed. Tailwind only sees class names written out in full.

A throwaway probe confirmed the two technical assumptions:

- All 54 component types it could load can be created without a renderer, and every parameter's default can be read. It
  couldn't load `WysiwygEditor`, because the probe project lacked the `HtmlSanitizer` assembly.
- Razor compiles C# raw string literals that contain component markup, both in `@code` and in an attribute.

## Approaches

- **1. Shared page components, with tables typed by hand.** A style change happens in one place, but the tables can go
  out of date again, as they have.
- **2. Shared page components, with tables read from the components (chosen).** Names, types and defaults come from the
  component itself. Only descriptions are written by hand. Slightly more work up front.
- **3. Shared class-name constants only.** The smallest change. Nothing keeps the pages in the same structure, so they
  would drift again.

Taking descriptions from the library's doc comments was ruled out: 198 parameters have none, and it means changing the
library.

The owner chose 2 on 2026-12-29.

## Decisions

Decisions marked *(call)* are the author's and open to correction.

### D1. The shared components

They live in a new `Components/` folder of the client project, one type per file. Names are the builder's call.

| Component | What it renders |
|---|---|
| `SamplePage` | The page frame: browser title, `h1`, intro, then the content. |
| `SampleSection` | An `h2`, an optional description, then the content in one, two or three columns. |
| `SampleExample` | An optional `h3` and description, the live example, and its code below it. |
| `SampleCode` | A code block. `SampleExample` uses it; pages use it for code that has no live example. |
| `SampleParameterTable` | The parameter table of one component (D4). |
| `SampleTable` | The same table look for hand-written rows, such as public methods and enum values. |
| `SampleList` | A bullet list of facts, such as what the keys do. |
| `SampleValue` | The line under an example that shows its bound value, a count or its last event. |

`SampleList` and `SampleValue` came in after the review of the whole branch (2026-12-30), which found eleven copies of the
list and three looks of the value line.

Pages use these instead of their own `h1`–`h3`, `pre`, `table` and bullet-list markup. Two exceptions: markup that is itself the
thing being shown (the Typography page's samples, the Wysiwyg preview, content inside a card), and the content of a
"real-world" demo.

`PRE_CSS` is removed.

### D2. The look

It starts from the style most input pages already share. Grays come from the kit's theme variables instead of Tailwind's
`gray` and `slate` *(call)*.

| Element | Style |
|---|---|
| Page | `max-w-7xl mx-auto p-6` |
| Title (`h1`) | `DISPLAY_MEDIUM` |
| Intro | `BODY_LARGE`, muted |
| Section title (`h2`) | `HEADLINE_MEDIUM` |
| Section description | `BODY_MEDIUM`, muted |
| Example title (`h3`) | `LABEL_LARGE` |
| Example | A bordered, rounded box: the live example on white, a divider, then its code |
| Code block | Light background, monospace, `text-xs`. Line breaks are kept, and long lines scroll inside the block |
| Tables | The kit's own table roles: `--theme-table-header`, `--theme-on-table-header`, `--theme-table-border` |

- "Muted" is `--theme-default-text`.
- Code is always visible: no dialogs and no expanders.
- Below the `md` breakpoint every section is one column. Wide tables and code scroll inside themselves, so the page
  never scrolls sideways.
- Section titles have no numbers, use sentence case, and have no emoji *(call)*. Sections that show the same thing have
  the same title on every page: "Sizes", "States", "Colors".

### D3. The order of a component page

1. **Title and intro.** One or two sentences: what the component is and when to use it. No "comprehensive showcase"
   filler.
2. **Examples.** Basic use first, then sizes, variants and colors, states, then anything specific to the component. Only
   the sections that apply.
3. **Keyboard and accessibility**, where the page has something to say about it today.
4. **Reference.** The parameters, then public methods and related types where they exist.

- The title is the component's class name (`MaviBadge`). Pages that cover several equal components keep a plain name:
  Buttons, Progress, Spinners and Tabs *(call)*. The browser title is the same text.
- Each example shows its own code. In a section that repeats one example across many values, such as every color scheme,
  one snippet serves the section.
- A page's separate "Code Examples" section goes away when its snippets repeat the live examples. Snippets that show
  something else stay, as `SampleCode`.
- **Pages built around a configurable demo** (Alert, Toastr, Backdrop, Dialog, Wysiwyg Editor) keep that demo as their
  first example, with its form. Its snippet shows the markup as the page has it, bound to the form's values. Fixed
  variations follow as `SampleCode`, without new live demos *(call)*.
- **Badge** also shows about 150 lines of plain elements styled with the `Tailwind.Theme.Badge` constants, the only place
  the sample app shows them. They stay, in their own section after the `MaviBadge` examples, with a snippet *(call)*.

### D4. Parameter tables

`SampleParameterTable` takes a component type and the descriptions of its parameters.

- **Read from the component:** every public `[Parameter]` property, its type and its default value, including those
  inherited from the framework's `InputBase` and `NavLink`. The default comes from a new instance of the component.
- **Ignored parameters** stay in the table, described as "Has no effect on this component." The table stays complete and
  true, and the list goes to the owner as possible library issues *(call)*.
- **Order:** `@bind-Value` first, because people need it first (the owner's decision after the pilot, 2026-12-30). Then
  the component's own parameters, then the inherited ones.
- **Types** read as they are written in C#: `string?`, `EventCallback<bool>`, and `TValue` rather than the type the
  sample happens to use.
- **Defaults:**
  - an enum shows its member name;
  - a generated id shows "generated";
  - `null`, an empty callback and empty content show "—".
- **Binding.** `Value`, `ValueChanged` and `ValueExpression` appear as one `@bind-Value` row *(call)*.
- **Required.** A parameter marked `[EditorRequired]` is labelled as required.
- **Descriptions of shared parameters** (`Id`, `Class`, `Style`, `Title`, and the common input parameters) are written
  once and used on every page. A page can replace one where its component behaves differently.
- **Related types**, such as `MaviDialogBaseParameters`, `TableParameters`, `MenuItem` and `MaviToastNotification`, use
  the same table over their public settable properties. A record without a parameterless constructor, such as
  `MaviToastNotification`, gives its defaults from its constructor parameters.

A parameter without a description, or a description for a parameter that doesn't exist, fails a test (D8). On the page a
missing description shows as "—", never as an error.

### D5. Where the text comes from

- Descriptions start from the plugin's reference files, the doc comments and the current pages. The component's code
  decides when they disagree.
- Differences found in the plugin's reference files are listed for the owner, not fixed here *(call)*.

### D6. Snippets

- Snippets are C# raw string literals, so they are written as they read, without escaping *(call)*.
- A snippet uses the same parameters and values as the example above it. Snippets that name parameters that don't exist
  are corrected.
- The MultiSelect page's "Custom Placeholder" demo sets a parameter the component doesn't have, so it shows nothing. It
  is removed, and named in the owner's list *(call)*.

### D7. Pages that don't document a component

- **Typography, Theme Colors, Screen Sizes and Line Icons** get the page frame, sections and code blocks, but no
  parameter table. The Screen Sizes demo keeps its colors, which are its point.
- **Home** gets the page frame. Its text and table stay as they are *(call)*.
  *2027-01-02: the table made way for an index of the demo pages, taken from the side menu.*
- **The layout's header** has an `h1`, "Blazor UI Kit", so each page would have two. It becomes a `span` with the same
  look *(call)*.

### D8. Tests

A new test project, `tests/Maviray.Blazor.Components.Samples.Material.Tests`, uses the packages the library's tests use
and is added to the solution, so CI runs it *(call)*. It keeps the library's tests independent of the sample app.

- **Shared components:** the parameter table's types, defaults, order, binding row and generic components; the code
  block keeps its line breaks.
- **Every page:** renders without an exception, and has exactly one `h1`.
- **Every component page:** has a parameter table for each component it documents, and every parameter has a description.
- **The standard itself:** a check on the page sources that fails on `gray-*` and `slate-*` classes and on the page's own
  `h1`–`h3`, `pre`, `table` or bullet-list markup, with a short list of allowed exceptions (D1, D7).
- **Not covered:** the published build. Publishing trims the client, and the parameter tables read the library by
  reflection, so the client project keeps both library assemblies whole (`TrimmerRootAssembly`). A script found no
  difference between the tables of both builds (2026-12-30), but no test repeats that.

## Rollout

1. The shared components and their tests.
2. Three pilot pages: Badge, one of the thinnest; Input String, one of the fullest; and Alert, which is built around a
   configurable demo. **The owner looks at them in the browser and approves or corrects the look before the other pages
   change.**
3. The remaining pages, one menu group at a time.
4. The page checks of D8, switched on for all pages once the last one is converted.

## Verification

- The solution builds, and both test projects pass.
- Every page is opened in the browser before and after its change, at desktop and phone width. Its demos are exercised,
  and the browser console shows no errors.
- The work ends with a list for the owner: anything removed or merged, ignored parameters and library bugs found, and
  differences in the plugin's reference files.

## Left to the builder

- Parameter names of the shared components, and how a page passes its descriptions.
- The exact spacing inside the example box, settled on the pilot pages.
- Which examples a thin page needs, within D3.
