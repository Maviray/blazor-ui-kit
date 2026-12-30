# Sample Page Standard Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give all 37 sample pages one look and one order, with parameter tables that are read from the components.

**Architecture:**
- **Shared pieces.** Seven small Razor components in the sample client draw the page frame, sections, examples, code and
  tables. Pages contain only their content.
- **Parameter reader.** `ParameterReader` reads names, types and defaults by reflection. Descriptions come from the page,
  or from one shared list for parameters that the library's base classes declare.
- **Tests as the standard.** A catalogue lists every page with its title and tables. A page is converted when it leaves
  the catalogue's pending list and the page tests pass.

**Tech Stack:** .NET 10 Blazor WebAssembly, Tailwind CSS 4.3, bUnit 2, xUnit v3, AwesomeAssertions, headless Chrome over
CDP for the browser checks.

**Spec:** `docs/superpowers/specs/2026-12-29-sample-page-standard-design.md`. D1–D8 below refer to its decisions.

## Global Constraints

- **Branch and commits.**
  - Work on `feature/201-sample-page-standard`, cut from `develop`, for issue #201.
  - Tasks don't commit. The controller makes local commits at the end of each phase, which the owner approved on
    2026-12-30. Nothing is pushed.
  - The subject is `#201 <imperative summary>`, and the message ends with
    `Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>`.
  - Never write GitVersion's semver bump token in a commit message. Stage explicit paths, never `git add -A`.
- **Untouched:** everything in `src/` and `plugins/`, routes, the side menu, `README.md`, `CHANGELOG.md`.
- **Encoding.** New `.razor` and `.cs` files are UTF-8 with a BOM. Existing files keep what they have:
  `PageWysiwygEditor.razor` has no BOM. Check `git diff --numstat` before each commit.
- **Code.** One type per file, no `partial`, constants in `UPPER_SNAKE_CASE`, class names written out in full.
- **Colors.** Shared components and page frames use theme variables, never Tailwind's `gray-*` or `slate-*`. "Muted" is
  `text-(--theme-default-text)`.
- **Titles.** Sentence case, no numbers, no emoji, no "Component" or "Complete".
- **Snippets.** C# raw string constants in the page's `@code`, named `<EXAMPLE>_CODE`, in the order of the examples.
- **Truth.** The component's source decides every description. The plugin references, doc comments and old pages are only
  starting points.
- **Commands** (`<scratch>` is the session's scratchpad folder):
  - Build: `dotnet build Maviray.Blazor.Components.slnx`. It also rebuilds `maviray.showcase.client.min.css`, which is
    committed with each phase.
  - Tests: `dotnet test --project tests/<project>/<project>.csproj --no-build`, with `--filter-class "*<Class>"` for one
    class. The library's suite has 2,610 tests and stays green.
  - App: `dotnet run --project samples/Maviray.Blazor.Components.Samples.Material --launch-profile http --artifacts-path <scratch>/run`,
    then http://localhost:5089.

## Review Focus

1. **A long title on a phone.** `MaviInMemoryTable` at `text-5xl` is wider than a 390px screen. The title wraps, and the
   page doesn't scroll sideways. (Task 1, and the browser check)
2. **Typing in a field on a page with a 30-row table.** The table is neither read nor rendered again. (Task 2)
3. **An open dropdown, menu or calendar near the edge of an example.** The example's box doesn't cut it off. (Task 1)
4. **Sources checked out with CRLF on Windows and LF in CI.** A snippet renders the same text from both. (Task 1)
5. **A published, trimmed build.** The parameter tables show the same rows as in development. (Task 11)

## The pages

"Tables" are the types that get a `SampleParameterTable`, in this order. "Methods" get one `SampleTable`. Methods that
exist only for JavaScript or disposal are left out.

| Page | Title | Tables | Methods |
| --- | --- | --- | --- |
| `Home` | Blazor UI Kit | | |
| `PageTypography` | Typography | | |
| `PageCustomColors` | Theme Colors | | |
| `PageScreenSizes` | Screen Sizes | | |
| `PageLineIcons` | Line Icons | | |
| `PageMaviIcon` | MaviIcon | `MaviIcon` | |
| `PageMaviProgress` | Progress | `MaviProgressCircular`, `MaviProgressLinear` | |
| `PageMaviSpinners` | Spinners | `MaviSpinnerBase`, `MaviSpinnerEqualizer` | |
| `PageMaviBadge` | MaviBadge | `MaviBadge` | |
| `PageMaviChip` | MaviChip | `MaviChip` | |
| `PageMaviAlert` | MaviAlert | `MaviAlert` | `Display` (2), `Hide` |
| `PageMaviSkeleton` | MaviSkeleton | `MaviSkeleton` | |
| `PageMaviToastr` | MaviToastr | `MaviToastr`, `MaviToastNotification` | |
| `PageMaviAccordion` | MaviAccordion | `MaviAccordion`, `MaviAccordionItem` | |
| `PageMaviBackdrop` | MaviBackdrop | `MaviBackdrop` | `Display`, `Hide` |
| `PageMaviCard` | MaviCard | `MaviCard` | |
| `PageMaviDialog` | MaviDialog | `MaviDialog`, `MaviDialogBaseParameters` | `Display` (6), `Hide`, `SetBusy`, `SetIdle` |
| `PageMaviDrawer` | MaviDrawer | `MaviDrawer` | `Display`, `Hide` |
| `PageMaviPanels` | MaviPanel | `MaviPanel` | |
| `PageMaviDropDownMenu` | MaviDropDownMenu | `MaviDropDownMenu`, `MenuItem` | |
| `PageMaviMenuVertical` | MaviMenuVertical | `MaviMenuVertical`, `MenuItem`, `MenuItemGroup` | `Refresh` |
| `PageMaviTabs` | Tabs | `MaviTabNavBar`, `MaviTab`, `MaviTabContent` | |
| `PageWysiwygEditor` | WysiwygEditor | `WysiwygEditor` | `GetContentAsync`, `GetTextAsync`, `SetContentAsync`, `ClearAsync`, `FocusAsync`, `RefreshAsync` |
| `PageMaviInMemoryTable` | MaviInMemoryTable | `MaviInMemoryTable`, `TableParameters` | `Refresh` |
| `PageMaviButton` | Buttons | `MaviButton`, `MaviButtonIcon` | |
| `PageMaviButtonGroup` | MaviButtonGroup | `MaviButtonGroup`, `ButtonModel` | |
| `PageMaviLink` | MaviLink | `MaviLink` | |
| `PageMaviCheckbox` | MaviCheckbox | `MaviCheckbox` | |
| `PageMaviSwitch` | MaviSwitch | `MaviSwitch` | |
| `PageMaviRadioGroup` | MaviRadioGroup | `MaviRadioGroup<>`, `MaviRadioGroupItem<>` | |
| `PageMaviSlider` | MaviSlider | `MaviSlider` | |
| `PageMaviInputString` | MaviInputString | `MaviInputString` | `SetError`, `ClearError` |
| `PageMaviInputNumber` | MaviInputNumber | `MaviInputNumber<>` | `SetError`, `ClearError` |
| `PageMaviInputDate` | MaviInputDate | `MaviInputDate<>` | `SetError`, `ClearError` |
| `PageMaviTextArea` | MaviTextArea | `MaviTextArea` | `GetCurrentText`, `SetError`, `ClearError` |
| `PageMaviDropdown` | MaviDropdown | `MaviDropdown<,>` | `SetError`, `ClearError` |
| `PageMaviMultiSelect` | MaviMultiSelect | `MaviMultiSelect<,>` | `SetError`, `ClearError` |
| `PageMaviAutocomplete` | MaviAutoComplete | `MaviAutoComplete<>` | `GetCurrentText`, `GetSelectedItem`, `SetSelection`, `Reset`, `SetError`, `ClearError` |

### Parameters without an effect

Their description is exactly `Has no effect on this component.` The source confirms these:

| Parameter | Components that ignore it |
| --- | --- |
| `Class` | every `MaviInputBase` input except `MaviSwitch`; `MaviToastr`, `MaviCard`, `MaviPanel`, `MaviChip`, `MaviRadioGroup`, `MaviRadioGroupItem`, `MaviMenuVertical`, `MaviTab`, `MaviAccordionItem` |
| `Style` | `MaviCheckbox`, `MaviMultiSelect`, `MaviSlider`, `MaviAccordion`, `MaviAccordionItem`, `MaviToastr`, `MaviCard`, `MaviPanel`, `MaviChip`, `MaviRadioGroup`, `MaviRadioGroupItem`, `MaviMenuVertical` |
| `Title` | `MaviAccordion`, `MaviBackdrop`, `MaviDialog`, `MaviDrawer`, `MaviToastr`, `MaviChip`, `MaviRadioGroup`, `MaviRadioGroupItem`, `MaviMenuVertical`, `MaviButtonGroup`, `MaviInMemoryTable`, `MaviTabContent`, `MaviTabNavBar` |
| Icons | `StartIcon` on `MaviTextArea`; `EndIcon`, `EndIconAlternative`, `EndIconDisabled`, `OnEndIconClick` and `ButtonLabel` on `MaviTextArea`, `MaviDropdown` and `MaviMultiSelect` |
| Others | `MaviPanel.Id`, `MaviTabContent.Id`, `MaviLink.ChildContent`, `MaviButtonIcon.TextTransform`, `MaviSpinnerEqualizer.Scale`, `Immediate` on `MaviDropdown`, `MaviMultiSelect` and `MaviAutoComplete`, `DisplayName` on every input |

The shared descriptions say what a parameter does where it works. A page writes its own text where its component differs,
which is every parameter in the table above, and these:

| Parameter | What it does there |
| --- | --- |
| `MaviSwitch.Class` | works, unlike on the other inputs |
| `MaviSwitch.Required` | also sets the browser's own `required` |
| `MaviCheckbox.Title` | only the accessible name, and only without a `Label` |
| `MaviMultiSelect.Title` | a tooltip on the label only |
| `MaviAutoComplete.ButtonLabel` | defaults to "Clear" or "Search" instead of "Action" |
| `Title` on `MaviButton`, `MaviTab`, `MaviDropDownMenu` | the visible text, and the tooltip |
| `Title` on `MaviAlert` | the visible heading, and the tooltip |
| `Title` on `MaviCard`, `MaviPanel`, `MaviAccordionItem` | the visible heading only |
| `Title` on `MaviBadge` | text for screen readers only |
| `Title` on `MaviIcon` | the accessible name, and the browser's tooltip |

Read the source of `ActiveClass` and `Match` on `MaviLink` before describing them: setting them didn't change the markup
in one test render.

---

## Phase 1: The shared pieces

### Task 1: The test project and the page components

**Files:**
- Create in `samples/Maviray.Blazor.Components.Samples.Material.Client/Components/`: `SampleText.razor`,
  `SampleCode.razor`, `SampleTable.razor`, `SampleExample.razor`, `SampleSection.razor`, `SamplePage.razor`
- Modify: the client's `_Imports.razor` (add `@using Maviray.Blazor.Components.Samples.Material.Client.Components`),
  `Pages/SamplePageBase.cs` (remove `PRE_CSS`), `Maviray.Blazor.Components.slnx`
- Create in `tests/Maviray.Blazor.Components.Samples.Material.Tests/`: the csproj, `Usings.cs`, `SampleTestBase.cs`,
  `Components/SampleTextTests.cs`, `SampleCodeTests.cs`, `SampleTableTests.cs`, `SampleExampleTests.cs`,
  `SampleSectionTests.cs`, `SamplePageTests.cs`

**Interfaces — produces** (namespace `Maviray.Blazor.Components.Samples.Material.Client.Components`; `*` marks
`[EditorRequired]`):

| Component | Parameters |
| --- | --- |
| `SampleText` | `string? Text` |
| `SampleCode` | `string Code`*, `bool Attached` |
| `SampleTable` | `string? Title`, `IReadOnlyList<string> Columns`*, `IReadOnlyList<IReadOnlyList<string>> Rows`* |
| `SampleExample` | `string? Title`, `string? Description`, `string? Code`, `RenderFragment? ChildContent` |
| `SampleSection` | `string Title`*, `string? Description`, `int Columns = 1`, `string? Code`, `RenderFragment? ChildContent` |
| `SamplePage` | `string Title`*, `string? Intro`, `RenderFragment? ChildContent` |

`SampleText` is this plan's addition to D1. It shows text between backticks as `<code>`, so that intros, descriptions and
table cells stay plain strings. Every string above except `Code` and the titles is rendered through it.

- [ ] **Step 1: Create the test project.** Copy the library test project's csproj: same properties and packages, without
  its CSS `None` items and without `Microsoft.Extensions.TimeProvider.Testing`. Reference the client project. Copy the
  page sources to the output:

  ```xml
  <None Include="..\..\samples\Maviray.Blazor.Components.Samples.Material.Client\Pages\**\*.razor"
        Link="Pages\%(RecursiveDir)%(Filename)%(Extension)" CopyToOutputDirectory="PreserveNewest" />
  ```

  `SampleTestBase : BunitContext` sets `JSInterop.Mode = JSRuntimeMode.Loose` and registers `AddMaviComponents()`,
  `AddLogging()`, and `ICircuitStateService` as `SampleCircuitStateService`, which `MaviMenuVertical` injects.

- [ ] **Step 2: Write the failing tests**

  ```csharp
  // SampleTextTests
  Render<SampleText>(p => p.Add(x => x.Text, "Leave `Value` unset")).Markup   // Backticks_BecomeCode
      .Should().Contain("<code").And.Contain(">Value</code>").And.NotContain("`");
  // UnpairedBacktick_StaysText: "a ` b" keeps its backtick and renders no <code>.
  // Markup_IsEncoded: "`<b>`" renders a code element whose TextContent is "<b>".

  // SampleCodeTests
  [Theory, InlineData("\n<A\n    B=\"1\"/>\n"), InlineData("\r\n<A\r\n    B=\"1\"/>\r\n")]
  public void Code_KeepsItsLines_WhateverTheLineEndings(string code) =>
      Render<SampleCode>(p => p.Add(x => x.Code, code)).Find("pre code").TextContent.Should().Be("<A\n    B=\"1\"/>");

  // SampleTableTests
  // Renders one <th scope="col"> per column and one <tr> per row, inside a wrapper with overflow-x-auto.

  // SampleExampleTests
  // WithoutCode_RendersNoCodeBlock: no <pre>.
  // WithoutTitle_RendersNoHeading: no <h3>.
  // Box_DoesNotClipItsContent: no ancestor of the live content has a class that starts with
  //     "overflow-", "transform", "scale-" or "translate-".

  // SampleSectionTests
  // Columns_SetTheGrid: 1 has no md:grid-cols-*, 2 has md:grid-cols-2, 3 has md:grid-cols-3.
  // Code_RendersOnceBelowTheExamples: one <pre>, after the grid.

  // SamplePageTests
  // Page_HasOneTitle: one <h1> with the title. LongTitle_CanWrap: the h1 has the class break-words.
  ```

- [ ] **Step 3: Run them.** `dotnet build Maviray.Blazor.Components.slnx`. Expected: it fails, because the components
  don't exist.

- [ ] **Step 4: Write the components** with the look of D2:
  - **`SamplePage`**: `<PageTitle>`, then `max-w-7xl mx-auto p-6`. The `h1` is `DISPLAY_MEDIUM` with
    `break-words focus:outline-none`, because the router focuses it after each navigation. The intro is `BODY_LARGE`,
    muted, `max-w-3xl`.
  - **`SampleSection`**: a `<section>` with its own bottom margin (`mb-12`). Pages with an `EditForm` nest sections in a
    `<form>`, so spacing can't come from the parent. The grid is `grid grid-cols-1 gap-6` plus the classes above.
  - **`SampleExample`**: `min-w-0`, so that long code scrolls inside its column. The box is
    `rounded-lg border border-(--theme-table-border)`, the live part white with `p-4`, then `border-t` and
    `<SampleCode Attached="true">`.
  - **`SampleCode`**: `overflow-x-auto text-xs` on `bg-(--theme-table-header)`. It converts line endings to `\n` and trims
    blank lines at both ends. `Attached` drops its own border and top corners.
  - **`SampleTable`**: the header has `bg-(--theme-table-header) text-(--theme-on-table-header)` and the kit's column
    title style (`text-xs font-semibold uppercase tracking-wider leading-5 font-ui`). Borders are
    `--theme-table-border`. Cells are `BODY_SMALL`, top-aligned.

- [ ] **Step 5: Run both suites.** Expected: all pass.

### Task 2: The parameter reader and its table

**Files:**
- Create in the client's `Components/`: `ParameterRow.cs`, `ParameterReader.cs`, `TypeNameFormatter.cs`,
  `SharedParameterDescriptions.cs`, `SampleParameterTable.razor`
- Test: `Components/ParameterReaderTests.cs`, `SharedParameterDescriptionsTests.cs`, `SampleParameterTableTests.cs`

**Interfaces**
- Consumes: `SampleTable`.
- Produces:

  ```csharp
  public sealed record ParameterRow(string Name, string Type, string Default, bool Required, string? Description);

  public static class ParameterReader
  {
      public static IReadOnlyList<ParameterRow> Read(Type type, IReadOnlyDictionary<string, string>? descriptions = null);
  }

  public static class SharedParameterDescriptions
  {
      public const string NO_EFFECT = "Has no effect on this component.";
      public static string? Find(Type declaringType, string rowName);
  }

  // SampleParameterTable: Type Type*, string? Title, IReadOnlyDictionary<string, string>? Descriptions,
  // and a public IReadOnlyList<ParameterRow> Rows { get; private set; } for the tests.
  ```

  Descriptions are keyed by row name, so the binding row's key is `@bind-Value`.

- [ ] **Step 1: Write the failing reader tests**

  ```csharp
  Names(typeof(MaviBadge)).Should().Equal(          // OwnParametersFirst_ThenInherited
      "Icon", "Text", "ThemeColorScheme", "ElementSize", "OnClick", "Id", "Class", "Style", "Title");
  Read(typeof(MaviMultiSelect<,>)).Should().HaveCount(34);   // ValueTrio_IsOneBindingRow: 36 parameters, 34 rows
  Names(typeof(MaviProgressCircular)).Should().Contain("Value").And.NotContain("@bind-Value");
  ```

  | Test case (component, row) | Type | Default |
  | --- | --- | --- |
  | `MaviDropdown<,>`, `@bind-Value` | `TValue?` | `—` |
  | `MaviInputString`, `@bind-Value` | `string?` | `—` |
  | `MaviDropdown<,>`, `OnSelectionChanged` | `EventCallback<ValueChangedCallbackParameters<TValue?>>` | `—` |
  | `MaviAutoComplete<>`, `OnSearch` | `Func<string, Task<IEnumerable<TItem?>>>?` | `—` |
  | `MaviInputNumber<>`, `Min` | `decimal?` | `—` |
  | `MaviButton`, `Width` | `string` | `"min-w-16"` |
  | `MaviButton`, `Id` | `string?` | `generated` |
  | `MaviButton`, `AdditionalAttributes` | `Dictionary<string, object>` | `[]` |
  | `MaviInputString`, `Label` | `string` | `""` |
  | `MaviInputString`, `MaxLength` | `int` | `3000` |
  | `MaviBadge`, `ElementSize` | `ElementSize` | `Regular` |
  | `MaviDialog`, `MaviDialogBaseParameters` | `MaviDialogBaseParameters` | `new()` |
  | `MaviToastNotification`, `Closable` | `bool` | `true` |
  | `MaviToastNotification`, `CreatedAt` | `DateTimeOffset` | `default` |

  Also:
  - `OnSearch` of `MaviAutoComplete<>`, `Heading` of `MaviDrawer`, and `Id` of `MaviToastNotification` are required.
    `Text` of `MaviBadge` isn't.
  - `MaviToastNotification` has no `CreatedAtOrNow` row, because it has no setter.
  - `Default_UnderGermanCulture_IsInvariant`: a test component with a `double` default of 0.5 reads `0.5`.
  - `EveryLibraryComponent_CanBeRead`: a theory over all exported, non-abstract `ComponentBase` types of the library.

- [ ] **Step 2: Write the failing description and table tests**
  - `Shared_CoversEveryBaseParameter`: `Find` has a text for each parameter declared by `MaviComponentBase`,
    `MaviAttributesComponent`, `MaviInputBase<>`, `MaviMaterialInputBase<>`, `MaviButtonBase`, `MaviSpinnerBase` and
    `InputBase<>`.
  - `Shared_IgnoresOwnParameters`: reading `MaviSlider` without descriptions leaves its own `Disabled` null.
  - `PageDescription_WinsOverShared`.
  - `Table_LabelsRequiredParameters`: `Heading` of `MaviDrawer` is followed by "(required)".
  - `MissingDescription_ShowsDash`: "—", and no exception.
  - `ParentRerender_DoesNotRenderTheTable`: after the parent renders again with the same `Type` and `Descriptions`,
    `RenderCount` is still 1 and `Rows` is the same instance.

- [ ] **Step 3: Run them.** Expected: the build fails, because the types don't exist.

- [ ] **Step 4: Implement the reader**
  - **Which properties:** for an `IComponent`, the `[Parameter]` properties. For any other type, public properties with a
    public setter.
  - **Order:** by the distance from the type to the class that first declares the property
    (`GetMethod.GetBaseDefinition().DeclaringType`), then by `MetadataToken`. An overridden `Id` therefore stays among the
    inherited ones.
  - **Types:** from `NullabilityInfoContext`, on the open generic type, so that `TValue` keeps its name.
  - **Defaults:** create two instances with the shortest public constructor, passing its parameters' own defaults, and
    close generics with `string`. A string that differs between the two is `generated`. Empty collections are `[]`, other
    objects `new()`, and a default date `default`.
  - **Required:** `[EditorRequired]`, or a constructor parameter without a default.
  - **Binding row:** only when both `Value` and `ValueChanged` exist. It is the first row (changed after the pilot).

- [ ] **Step 5: Implement the rest**
  - `SharedParameterDescriptions` is keyed by the generic type definition of the declaring base class and the row name.
    `MaviInputBase<>.Class` and `InputBase<>.DisplayName` are `NO_EFFECT`.
  - `SampleParameterTable` reads in `OnParametersSet`, only when `Type` or `Descriptions` changed, and otherwise returns
    `false` from `ShouldRender`. Its columns are Parameter (Property for a type that isn't a component), Type, Default
    and Description. `Title` is shown as an `h3`.

- [ ] **Step 6: Run both suites.** Expected: all pass.

### Task 3: The page standard as tests, and the browser check

**Files:**
- Create in the test project's `Pages/`: `SamplePageEntry.cs`, `SamplePageCatalog.cs`, `PageStandardTests.cs`
- Modify: the client's `Layout/MainLayout.razor` (the header's `h1` becomes a `span` with the same classes)
- Create outside the repo: `<scratch>/page-check/page-check.mjs`

**Interfaces — produces:**

```csharp
internal sealed record SamplePageEntry(Type Page, string Title, params Type[] Tables);
// SamplePageCatalog.All: the entries of "The pages" above. SamplePageCatalog.Pending: IReadOnlySet<Type>.
```

- [ ] **Step 1: Write the catalogue and the tests.** `Pending` starts with every page.
  - `Catalog_ListsEveryRoutedPage`: the routed types of the client assembly, except `NotFound`, are exactly the
    catalogue's pages. A page added later has to join the standard.
  - For each page that isn't pending:
    - `Page_HasOneTitle`: exactly one `h1`, whose text is the entry's title.
    - `Page_HasItsTables`: the rendered `SampleParameterTable`s have the entry's types, in order.
    - `Page_DescribesEveryParameter`: every row has a description, and every key in `Descriptions` names a row. The
      failure message lists them.
    - `Page_UsesTheSharedMarkup`: the source matches neither `<(h1|pre|table)\b` nor `\b(gray|slate)-\d{2,3}\b`. No page
      needs an exception today. If one does, add it to the catalogue with its reason.

- [ ] **Step 2: Prove that the tests bite.** Take `PageMaviBadge` out of `Pending` and run `PageStandardTests`. Expected:
  its title, tables and markup tests fail. Put it back; expected: all pass.

- [ ] **Step 3: Write `page-check.mjs`** without dependencies: Node 24's `WebSocket`, and the installed Chrome with
  `--headless=new`. It takes an output folder and an optional list of routes, checks four pages at a time, and should
  finish in about a minute. For each route, at 1440×900 and 390×844, it:
  - waits until the page is interactive;
  - at 390px, collapses the side menu, which otherwise leaves the page only 134px;
  - saves a screenshot of the whole page, whose scrolling element is `<main>`;
  - prints the number of `h1`s, whether `main` scrolls sideways, and any console errors.

- [ ] **Step 4: Save the baseline** of all 38 routes to `<scratch>/page-check/before`, and keep the printed results. Every
  later task compares with it.

- [ ] **Step 5: Change the header's `h1` to a `span`** and compare its look with the baseline. Run both suites.

**End of phase 1.** Commits: `#201 Add the design and plan for the sample page standard`, then
`#201 Add the shared sample page components and their tests`.

---

## How to convert a page

Every page task follows these steps for each of its pages. The pilot pages (`PageMaviBadge`, `PageMaviInputString`,
`PageMaviAlert`), which the owner approved on 2026-12-30, are the reference for everything these steps leave open.

**Settled by the pilot:**
- The same section has the same title on every page: "Sizes", "States", "Colors", "Icons and actions", "Reference". In
  "Reference", the tables are titled "Parameters" and "Methods"; with several types, each table is titled with its type.
- The section on keys and screen readers is "Keyboard and accessibility", or "Accessibility" for a component that takes no
  keyboard input.
- A snippet defines every handler, field and `@ref` it names, except the model behind `_model`. Continuation lines are
  indented by 4 spaces, not aligned under the first attribute.
- Methods tables use `SharedMethodRows` for their columns and for `SetError` and `ClearError`.
- A parameter that a demo sets but that can never show is removed from the demo, and noted for the owner.
- A text about a parameter that depends on another one names that condition, such as `InferFromModelAttributes`.

1. **Turn its tests red.** Take the page out of `Pending`, run `PageStandardTests`, and see it fail.
2. **Rebuild the frame.** `SamplePage` holds the sections in the order of D3: examples, keyboard and accessibility,
   reference. An `EditForm` closes after the last example with its submit button, so the reference sits outside it.
3. **Move the examples.** Keep every live demo with its parameters and handlers, unless this plan removes it. Put the
   snippet with its example. When a section repeats one example across many values, use the section's `Code`.
4. **Write the snippets** from the live markup: same parameters, same values. The bound expression may be shortened to
   `_model.<Property>`. Every parameter in a snippet exists on the component.
5. **Write the descriptions** in a `static readonly` dictionary, so that the table doesn't render again. Read the
   component's source for each one, and check inherited parameters against "Parameters without an effect".
6. **Turn its tests green**, then run both suites.
7. **Compare in the browser.** Run `page-check.mjs` for the page. Expected: one `h1`, no sideways scrolling at either
   width, no console error that the baseline lacks. Look at both screenshots next to the baseline, then use each
   interactive demo once.
8. **Note for the owner**, in `<scratch>/owner-list.md`: anything removed or merged, ignored parameters and library bugs
   found, and differences in the plugin's references.

## Phase 2: The pilot pages

### Task 4: Badge, Input String and Alert

**Files:** `Pages/DataDisplay/PageMaviBadge.razor`, `Pages/Inputs/PageMaviInputString.razor`,
`Pages/Feedback/PageMaviAlert.razor`, `SamplePageCatalog.cs`

- [ ] **Step 1: Convert Badge.** Sections:
  - "Sizes": three examples, one per size.
  - "Clickable and static": explains that `OnClick` makes it a button, and otherwise it is a `span`.
  - "Colors": the eight roles, with one snippet.
  - "Custom color": the four `Class="text-*"` badges.
  - "Badge styles without the component": the `Tailwind.Theme.Badge` constants, light and dark side by side, with one
    snippet. Loops over the constants may replace the repeated markup, as long as it renders the same badges.
- [ ] **Step 2: Convert Input String.** Its seven example sections stay in their order, without numbers. "ConvertEmptyToNull"
  becomes "Empty text as null". `SetError` and `ClearError` get a `SampleTable`.
- [ ] **Step 3: Convert Alert.** The first section is the demo with its form and `MaviAlert`. Its snippet shows the
  markup as the page has it, and the call to `Display`. "Fixed variations" follows as `SampleCode`: one alert per variant,
  a dismissible one with `OnDismiss`, and one with an `Icon`.
- [ ] **Step 4: Open an example's popups.** On the Alert page, open both dropdowns at both widths. Expected: the example's
  box doesn't cut them off.
- [ ] **Step 5: Stop for the owner.** Start the app and give the owner the three routes, with before and after
  screenshots. Settle the spacing of the example box here. **No other page changes until the owner approves the look.**

**End of phase 2.** Commit: `#201 Convert the Badge, Input String and Alert pages`.

---

## Phase 3: The remaining pages

Tasks 5–10 don't depend on each other. They share only `SamplePageCatalog.cs` and the generated CSS.

### Task 5: Base and Home

**Files:** `Pages/Home.razor` and the seven pages in `Pages/Base/`

- [ ] **Convert each page.**

| Page | Decisions |
| --- | --- |
| Home | The first paragraph is the intro. The other text, the links and the table stay as they are. |
| Typography | One section per group (Display, Heading, Headline, Title, Body, Label), one example per style. The usage snippet goes to the top. |
| Theme Colors | One section per group of swatches, as today. |
| Screen Sizes | The colored box is the one example, with a minimum height instead of `h-full`. A snippet shows two of its lines. Its colors and emoji stay. |
| Line Icons | One example with the three sizes, and its snippet. |
| MaviIcon | "Basic use" with the two icons of today's snippet, now live, then "All icons" with the variant select. The note on `MaviButtonIcon` goes to the intro. |
| Progress | A section per component, then accessibility (role, name, reduced motion). |
| Spinners | A section per spinner, each with its three sizes and its existing snippet. The `<hr>`s go. The first table is titled "All spinners"; six near-identical tables would hide the two parameters that differ. |

### Task 6: Data Display and Feedback

**Files:** `Pages/DataDisplay/PageMaviChip.razor`, `Pages/Feedback/PageMaviSkeleton.razor`,
`Pages/Feedback/PageMaviToastr.razor`

- [ ] **Convert each page.**

| Page | Decisions |
| --- | --- |
| MaviChip | "Complete Chip Matrix" becomes "All variants and sizes", with one snippet. `CssClass` works and `Class` doesn't, so both descriptions say so. |
| MaviSkeleton | Its seven example sections stay. "Real-world Composition Examples" becomes "Compositions". |
| MaviToastr | The demo comes first, then "Toasts inside a dialog". The eight code examples follow as `SampleCode`, without the ones that repeat the demo's snippet. `MaviToastr` stays outside the sections. |

### Task 7: Surfaces

**Files:** the six pages in `Pages/Surfaces/`

- [ ] **Convert each page.**

| Page | Decisions |
| --- | --- |
| MaviAccordion | "Colors" with one snippet, then "Custom summary" with its own. |
| MaviBackdrop | The demo comes first, and the six code examples follow as `SampleCode`. The `BackdropOpacity` values become a `SampleTable`. The "Common Use Cases" cards become one sentence of the intro. |
| MaviCard | One section with three columns, Filled, Outlined and Text, each with all color schemes. One snippet. |
| MaviDialog | The demo comes first, and the usage examples follow as `SampleCode`. Each `Display` overload gets a row in the methods table. |
| MaviDrawer | Both drawers stay live. "Usage" becomes the snippet of the first one, when they match. |
| MaviPanel | "Colors", with one snippet. |

### Task 8: Navigation, Editors and Tables

**Files:** the three pages in `Pages/Navigation/`, `Pages/Editors/PageWysiwygEditor.razor`,
`Pages/TablesAndGrids/PageMaviInMemoryTable.razor`

- [ ] **Convert each page.**

| Page | Decisions |
| --- | --- |
| MaviDropDownMenu | Two examples, with the result of the last click below them. Today's paragraph becomes "Keyboard and accessibility", as a list. |
| MaviMenuVertical | "Sizes" and "Dark mode", three columns each. The intro says that the menu needs `ICircuitStateService` registered, with that line as `SampleCode`. |
| Tabs | The seven examples lose "Example n:". |
| WysiwygEditor | The demo with its live preview comes first, then "Control from code" and "Set content". The page's `<style>` for the preview stays. The events table goes, because the parameter table covers it. |
| MaviInMemoryTable | Sections 1–7 stay, without numbers. "Data model" is the last example section, as `SampleCode`. |

### Task 9: Inputs, buttons and choices

**Files:** in `Pages/Inputs/`: `PageMaviButton.razor`, `PageMaviButtonGroup.razor`, `PageMaviLink.razor`,
`PageMaviCheckbox.razor`, `PageMaviSwitch.razor`, `PageMaviRadioGroup.razor`, `PageMaviSlider.razor`

- [ ] **Convert each page.**

| Page | Decisions |
| --- | --- |
| Buttons | Today's sections stay. `MaviButtonIcon` has its own section. |
| MaviButtonGroup | Today's sections stay, with one snippet per section. |
| MaviLink | One example per variant, showing its three sizes. "Usage Examples" stays only where it shows something else. |
| MaviCheckbox | The "Features Showcase" list goes. "Accessibility Features" becomes "Keyboard and accessibility", with each line checked against the source. |
| MaviSwitch | "Quick Start" becomes "Basic use". "Code Examples" goes where it repeats a live example. |
| MaviRadioGroup | The snippets move out of the dialog to their examples. The dialog and its five buttons go, because they only showed code. |
| MaviSlider | "Code Examples" goes where it repeats a live example. The accessibility list is checked against the source. |

### Task 10: Inputs, fields

**Files:** in `Pages/Inputs/`: `PageMaviInputNumber.razor`, `PageMaviInputDate.razor`, `PageMaviTextArea.razor`,
`PageMaviDropdown.razor`, `PageMaviMultiSelect.razor`, `PageMaviAutocomplete.razor`

- [ ] **Convert each page.** Use the same section titles as Input String: "Sizes", "States", "Colors" and so on.

| Page | Decisions |
| --- | --- |
| MaviInputNumber | "Rules for every type" stays the first section, then one section per type. |
| MaviInputDate | "Disable Date Picker overlay" becomes "Without the calendar". |
| MaviTextArea | "Programmatic Access" becomes "Read the text from code". |
| MaviDropdown | "Programmatic Validation State" becomes "Set an error from code", here and on MaviAutoComplete. |
| MaviMultiSelect | The "Custom Placeholder" demo goes: the component has no `PlaceholderText`. |
| MaviAutoComplete | The six search settings stay together in "Search behavior". |

**End of phase 3.** Commits, one per task: `#201 Convert the <group> sample pages`.

---

## Phase 4: The final checks

### Task 11: Switch the standard on, and check the whole

- [ ] **Step 1: Remove `Pending`** from the catalogue and the tests. Run both suites. Expected: all pass.
- [ ] **Step 2: Check all 38 routes** with `page-check.mjs`. Expected: one `h1` each, no sideways scrolling at either
  width, no console error that the baseline lacks.
- [ ] **Step 3: Check the published build.** `dotnet publish samples/Maviray.Blazor.Components.Samples.Material -c Release --artifacts-path <scratch>/publish`,
  run it, and open Input String and MultiSelect. Expected: 29 and 34 rows once the page is interactive, with the same
  types and defaults as in development.
- [ ] **Step 4: Check the boundary.** `git diff --stat develop` lists nothing under `src/` or `plugins/`, and
  `git diff --numstat` shows no file rewritten by its line endings.
- [ ] **Step 5: Hand over.** Give the owner the contents of `<scratch>/owner-list.md`, plus the two wrong menu badges
  (Base says 9 and has 7 pages, Inputs says 18 and has 14). Propose the commit
  `#201 Check every sample page against the standard`. Push and open the PR only when asked.
