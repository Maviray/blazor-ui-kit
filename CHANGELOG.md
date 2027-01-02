# Changelog

Changes to the Maviray.Blazor.Components packages (Core, Material, Tailwind).

## 1.6.1 (2027-01-02)

### Fixed

- `MaviValidationMessage` puts its `Class` and `Style` on the message (#332). It accepted both without using them.
- `MaviCssGridTable` with `OnRowClick`: the cells line up with their column's title (#333). They were always at the
  left. A column that sets no alignment is centred, as it is without `OnRowClick`: to keep it at the left, set
  `HorizontalPosition.Left` on it.
- `MaviCssGridTable` shows `NoDataContent` or `NoDataAvailableTitle` when its filters leave no row, as
  `MaviInMemoryTable` does (#333). It showed nothing between the filters and the footer.
- `MaviCssGridTable` applies `PaginationHorizontalAlignment` (#333). With `Left` or `Center`, the page size list and the
  paging buttons sit there together. The default, `Right`, looks as before.

## 1.6.0 (2027-01-02)

A component keeps its generated id when an app passes an empty one, `MaviDatePicker` and `MaviTablePagination` get an
id, and `MaviBadge` shows its `Title` as a tooltip again. No parameter is removed or renamed.

### Added

- `MaviDatePicker` and `MaviTablePagination` take `Id`, `Class` and `Style` (#328). They had no id at all.
- A component of your own that inherits `MaviComponentBase` can override `IdPrefix`, the start of its generated id
  (#328).

### Fixed

- A null or blank `Id` counts as not set, so the component keeps its generated id (#328). It used to end up with no id
  or an empty one, and the parts of a menu, drawer or date field got ids such as `-button`, the same for each one on the
  page. The buttons of a `MaviRadioGroup` with an empty `Id` weren't one group for the browser.
- `MaviValidationMessage` puts its `Id` on the message (#328). It accepted one without using it.
- `MaviBadge` shows its `Title` as a tooltip again (#327). Since 1.0.0 only screen readers got it, so nothing told a
  mouse user what the icon stands for.

## 1.5.1 (2027-01-02)

### Fixed

- `LogIfEnabled`, the `ILogger` extension in Core, writes each entry at the level you pass (#320). It wrote every entry
  at Information, so a log filter for warnings dropped its errors. `ComponentLogLevel` still sets the lowest level it
  writes. The library's own components don't use it, so this matters only to an app that calls it.

## 1.5.0 (2026-12-31)

`MaviAccordion` gets a new look, and the WYSIWYG editor and the option lists keep their rounded corners whole. No
parameter is added, removed or renamed.

### Changed

- `MaviAccordion` looks the same in every `ColorScheme`, which now colors only the headers' text and arrow (#317). An
  accordion with a color scheme loses its colored header background when you update.
  - Every header has the `--theme-light-one` background, and `--theme-light-two` under the pointer. The open content is
    white.
  - A 1px `--theme-light-four` line runs around the accordion, between the items and between an open header and its
    content. The border and the dividers used to have the header's own color, so they didn't show. `Dividers="false"`
    still removes the lines between the items.
  - The shadow is gone, and the subtitle is no longer faded.
  - The last item has no line under it, also without `IsLast`.
- `maviray.material.min.css` no longer contains the classes `opacity-80` and `hover:brightness-95`, which only the
  accordion used (#317). An app without its own Tailwind build that uses them has to define them.

### Fixed

- `MaviAccordion`: a header shows its whole focus outline (#317). The accordion cut it off, so a closed header showed no
  keyboard focus.
- `WysiwygEditor`: the border has no gaps at the rounded corners any more (#316). The toolbar, the editing area and the
  code view follow the editor's corners, also when a `Class` sets another radius.
- `WysiwygEditor`: the code view's text box fills the editor's frame (#316). It had a second border and a white strip
  below it.
- `MaviDropdown`, `MaviMultiSelect` and `MaviAutoComplete`: a highlighted option at the edge of a scrolled list no
  longer makes the list's rounded corner square (#316).

## 1.4.0 (2026-12-31)

This release fixes about 90 faults in the form fields, buttons, menus, dialogs, tables and the WYSIWYG editor, and adds
a few parameters. Nothing is removed, but many parameters that had no effect now work, and some behavior changes: read
the upgrade notes before you update.

### Upgrade notes

Check these when you update an app:

- **Rebuild.** An app or library that uses `MaviTabNavBar.Context` or `MaviTab.ShowTitleOnBreakpoint` has to be compiled
  again. `ShowTitleOnBreakpoint` is nullable now, so code that reads it must handle null.
- **Obsolete properties.** `ButtonType`, `ElementSize`, `TextTransform`, `ElementVariant` and `Width` of `ButtonModel`,
  and `MaviAccordionItem.IsFirst`, give a compiler warning. They never had an effect: remove them (#218, #256).
- **Values that were ignored now apply.** Look for ones your app already passes:
  - `Class`, `Style` and `Id` on the inputs and other components listed under Fixed;
  - content between the tags of `MaviButton` and `MaviLink`;
  - `ButtonModel.ButtonRole`: a group button with `Submit` or `Reset` acts on the form around it;
  - `MaviMultiSelect.MaxVisibleChips`: by default the field shows three chips, then "+N". `0` shows them all;
  - `Hidden` and `Disabled` on menu items, and the icons, badges and selected state of a drop-down menu's items;
  - the alignment and `IsNavigational` of `MaviInMemoryTable`'s columns;
  - `Scale` on `MaviSpinnerEqualizer`, and `LastLineWidth` on a `FullWidth` skeleton, whose last line is now 60% wide.
- **Fields reject more.**
  - A date typed outside `Min` and `Max` shows an error. A typed month or week counts as inside when any of its days is.
  - `[Required]` fails for a `MaviMultiSelect` whose list is `null`. Emptying a selection that started as `null` binds
    `null` again.
  - Text an integer field can't read is an error and keeps the value. It used to bind `0` or `null`.
- **`MaviAutoComplete` follows its value.** Setting the bound value replaces the text, also while the user types, and
  deleting the text clears the value. If an app passes `Value` but ignores `ValueChanged`, the old value returns.
  - With a value bound, text that matches no option gives way to the value's text when the user leaves the field.
  - Enter submits the form only when the text is the value's own, was deleted, or found nothing in the last search.
    Other text is searched first. The [migration guide](docs/migration-1.0.md) has the details.
- **`MaviLink` marks the current page** by prefix, as Blazor's `NavLink` does. Give a link to `/`
  `Match="NavLinkMatch.All"`, or it is marked on every page.
- **`MaviSwitch` with `Required`** no longer makes the browser refuse to submit the form while the switch is off.
  Validate the value, or pass the HTML attribute `required`.
- **`MaviDialog` while busy.**
  - Its buttons are disabled, so the user can't press Cancel to leave a long-running handler.
  - `SetBusy` called outside a handler lasts until `SetIdle`: call `SetIdle` in a `finally`.
  - `Display` called from a handler ends the busy state, and its callback runs on the next click. A handler that goes on
    working calls `SetBusy` after it.
- **`MaviBackdrop.InitiallyActive`** is read once. To show the backdrop later, use `Visible`.
- **Tooltips.** A field's tooltip is its `Title` only, no longer its helper text.
- **Row actions.** `OnRowContextMenuClick` gets the row's own copy of the action, so don't compare it by reference with
  your object. A change to that object after the data was fetched shows after `Refresh`.
- **Vertical menu groups.** A click on a group's header only opens or closes it: it no longer sets `Selected` on the
  group or calls `MarkActive` on items of your own `IMenuItem` type.
- **`WysiwygEditor`.** A registered `IHtmlSanitizer` also gets pasted and dropped HTML. `OnEditorBlurAsync` can't be
  called from JavaScript any more.
- **Accessible names.** Screen readers no longer read an icon font's glyph, so an icon-only button needs a `Title` or an
  `aria-label`, or an `AriaLabel` on its `ButtonModel`. `MaviRadioGroup` is a `radiogroup` itself: remove one you
  wrapped around it.
- **CSS and test selectors.**
  - Buttons have no `role` attribute, so `[role=button]` doesn't find them.
  - Skeletons have no `role="status"`, and read-only radio buttons aren't `:disabled`.
  - The content of `MaviDialog` and `MaviDrawer` sits in a `<div class="contents">`, so it is no direct child of the
    body.
  - `Tailwind.Theme.NavLink.DISABLED` no longer has `pointer-events-none`: an element of your own that uses it reacts to
    clicks.
- **bUnit tests in strict mode** need a setup for the script that an integer `MaviInputNumber` loads on focus, and for
  the one of an indeterminate `MaviCheckbox`.

### Look and feel

- Tab titles show on phones, so a tab bar is wider there and may scroll sideways (#267).
- `HEADING_LARGE` and `HEADING_XLARGE` are 30px on phones, where they were larger than on desktops (#245). All four
  `HEADING_*` constants take their color from `--theme-dark-text` (#246).
- A `MaviBadge` with a count is wider: the count sits beside the icon instead of covering it (#244).
- `MaviCard` is never wider than its container (#258), and the `WIDTH_*_FLUID` dialog sizes fit a phone (#264).
- The icon in `MaviDropDownMenu`'s round button is centered, about 2px lower than before (#193).

### Added

- `MaviDropDownMenu`: `ElementSize`, `ElementVariant` and `ThemeColorScheme` make the round `ShowIconAsTitle` button
  match a `MaviButtonIcon` beside it. Without them it stays the 36px grey circle (#193).
- `MaviTabNavBar.Context` is a parameter. Give the bar and its `MaviTabContent` panels one `MaviTabContext`, and the
  first panel shows at once (#266).
- `MenuPopupItem` has `Icon`, `BadgeText`, `BadgeColor` and `Selected` (#270).
- `MaviRadioGroup`: `Label`, visible text that also names the group, and other HTML attributes (#228).
- `MaviSkeleton` takes `Id`, `Title` and other HTML attributes. `Id` or `data-testid` used to throw at render (#251).
- `MaviButton` shows its child content in place of the `Title` text (#232).
- `MaviAlert.Display()` shows the `Title` and `Text` set in markup (#243).
- `MaviToastr.AriaLabel` names the notification area, "Notifications" by default (#254).
- `ButtonModel.AriaLabel` names a group button that shows only an icon (#217).
- `TableParameters`: `RowCountFormat`, `FilterLabelFormat`, `PaginationLabel` and `LoadingLabel` translate the tables'
  last four fixed English texts. `MaviTablePagination` has a `Label` (#279).
- `MaviTableColumn` and `TableColumnAttribute`: `IsHorizontalTextAlignmentSet` tells whether a column sets its alignment
  (#271).

### Fixed

**All fields**

- `Class` works on every input, not only on `MaviSwitch`, and goes on the element that `Width` sizes. `Style` also works
  on `MaviCheckbox` and `MaviMultiSelect` (#240).
- Tab reaches the button at the end of a text, number or date field, such as the password toggle, and the button of a
  `MaviAutoComplete` with `OnEndIconClick`. While that handler runs, the button keeps the focus (#211).
- The helper text no longer appears as a tooltip (#215).
- Error messages about unreadable input name the field's `DisplayName`, or else its label (#242).

**`MaviInputNumber`**

- An integer with a thousands separator no longer turns into an empty field when the user leaves it (#203).
- Text the browser can't read in an integer field, such as `1-2`, shows an error (#204), also when Enter submits a
  `novalidate` form (#306).

**`MaviInputDate`**

- A week field shows and reads ISO weeks, such as `2026-W20` (#205).
- Typed dates are checked against `Min` and `Max` (#206), and a `[Range]` on the model limits the calendar (#207).
- Picking a day keeps the time, and typing a time keeps the date (#208).
- With `Immediate` and the calendar on, the text is no longer rewritten while the user types (#209).
- Retyping the same date in another form puts the field's format back. `MaviInputNumber` does the same (#210).
- With its own `EndIcon`, Alt+Down in the field opens the calendar (#211).

**`MaviAutoComplete`, `MaviDropdown` and `MaviMultiSelect`**

- `MaviAutoComplete`: a read-only field has no clear button (#212). The text follows a value set in code, and
  `ClearOnSelect` leaves the field empty (#213). Deleting the text clears the bound value (#214). Enter no longer
  submits a form with the old value while other text shows (#305).
- `MaviMultiSelect`: `MaxVisibleChips` works (#233). `ValueChanged` runs when an option is chosen or removed (#234). A
  `null` list stays `null` until the user chooses something (#235). Enum options show their `[Display]` names (#236).
  `Title` is the field's tooltip (#239).
- `MaviDropdown` and `MaviMultiSelect`: `int` items bind to an `int?` value without a `ValueSelector`. The drop-down
  bound `null` (#237).
- `MaviAutoComplete` and `MaviDropdown`: choosing an option raises `EditContext.OnFieldChanged` once, not twice (#304).

**Switch, checkbox, radio group and slider**

- `MaviSwitch`: `Required` is announced as on the other inputs and no longer blocks the form (#216).
- `MaviCheckbox`: screen readers announce the indeterminate state (#227).
- `MaviSwitch` and `MaviCheckbox` show no required mark while disabled or read-only (#238).
- `MaviRadioGroup` has the `radiogroup` role and links its helper text (#228). Tab reaches a read-only group (#229).
- `MaviSlider` calls `ValueChanged` once per value, not again when the user lets go (#230). A disabled slider is dimmed
  as a whole (#231).

**Buttons and links**

- Icon font glyphs are no longer part of a button's name (#217), and submit and reset buttons have no invalid role
  (#222).
- `MaviButton`: while `OnClick` runs, another click or Enter no longer submits the form again (#223). On Blazor Server a
  second click can still get through before the browser has the new render.
- `MaviButtonGroup`: `ButtonModel.ButtonRole` works (#218), a single button is round on both sides (#224), and a button
  disabled through its model doesn't react to hover (#225).
- `MaviLink`: `ActiveClass`, `Match` and child content work, and the current page's link has `aria-current="page"`
  (#219). A disabled link is announced as disabled (#220) and doesn't run `OnClick` (#221).
- Disabled icon buttons and links show their tooltip and the not-allowed cursor (#226).

**Menus and tabs**

- `MaviDropDownMenu` and `MaviMenuPopup`: after a choice, the focus goes back to the button only if the item's handler
  hasn't moved it, such as into a row it added (#192).
- `MaviDropDownMenu` shows its items' icons, badges and selected state (#270). With no items to show, its button and
  that of `MaviMenuPopup` are disabled (#302).
- `Hidden` items are left out of `MaviMenuVertical` and `MaviDropDownMenu`, and `Disabled` items of the vertical menu do
  nothing (#269).
- `MaviMenuVertical`: the current page's link stays marked after a click on an item without an address (#268) or on a
  group's header (#301).
- `MaviTabContent` switches with its tab without a new render of the page (#266).
- `MaviTab`: titles show at every width unless `ShowTitleOnBreakpoint` is set (#267).

**Dialog, drawer and backdrop**

- `MaviDialog`: `Display(parameters)` applies `HideOverflow` and `ContainerOverrideCss` (#261), and `Display` called
  from a button's handler keeps the dialog open for a follow-up question (#262).
- While a `MaviDialog` is busy, its buttons are disabled (#263). While it or a `MaviDrawer` is busy, the keyboard can't
  reach the content behind the spinner, and the focus returns to its field afterwards (#307).
- `MaviDialog` and `MaviDrawer`: the focus also returns to its field when Chrome closes a busy dialog on a second Escape
  and it opens again, and in a drawer whose `CanClose` refuses.
- `MaviBackdrop`: with `InitiallyActive`, a backdrop the user closed stays closed (#259). The comments on `ZIndex` and
  clicks are corrected (#260).

**Tables** (`MaviInMemoryTable` and `MaviCssGridTable`)

- `MaviInMemoryTable` applies a column's `HorizontalTextAlignment` and `IsNavigational` (#271).
- The filters stay after `Refresh` (#274), and typing in a second filter box soon after the first keeps both (#275).
- A `bool` column without labels shows `True` or `False` instead of empty cells (#272).
- `OnRowContextMenuClick` gets an action that names its row in `RowId` and `RowGuid` (#273).
- The rows-per-page list shows the collection's page size, also one that isn't 10, 25, 50 or 100 (#303). A
  `TableDataCollection.PageSize` below 1 sets the default, 10. Zero used to throw.
- `MaviCssGridTable`: the footer wraps in a narrow container, so no paging button is cut off (#248).

**`WysiwygEditor`**

- On Blazor Server, content over 32 KB no longer drops the connection (#298). Content over 64 MB isn't read:
  `GetContentAsync` and `GetTextAsync` throw `InvalidOperationException`.
- Pasted and dropped HTML is sanitized before it is inserted, so nothing shows that won't be saved. Over 10 MB, only the
  plain text is inserted (#281).
- Save and `GetContentAsync` use the HTML in an open code view (#286). `ReadOnly` applies and closes the code view, and
  `Disabled` switches it off (#280). The formatting buttons are disabled while it is open (#300).
- A disabled editor's toolbar can't be used with the keyboard (#277), and disabling the editor while it has the focus
  keeps the last edits (#278).
- The user can always leave fullscreen, also when the editor becomes read-only or disabled (#299).
- The toolbar's popovers stay inside a narrow window (#276).
- Known limitation: in WebAssembly the page doesn't respond while a large paste is sanitized. 5,000 styled spreadsheet
  cells took about 9 seconds.

**Other components**

- These pass on parameters they ignored (#241):
  - `Class` and `Style`: `MaviCard`, `MaviPanel`, `MaviChip`, `MaviRadioGroup`, `MaviRadioGroupItem`, `MaviToastr`,
    `MaviMenuVertical`, `MaviAccordionItem` and `MaviCssGridTable`;
  - `Id`: `MaviPanel` and `MaviCssGridTable`;
  - `Style`: `MaviAccordion` and `MaviSlider`;
  - `Class`: `MaviTab`;
  - `Title`, as a tooltip: `MaviChip` and `MaviRadioGroupItem`.
- `MaviAccordionItem`: screen readers hear whether a section is open (#255).
- `MaviCard` and `MaviPanel` follow later changes of color, variant and width (#257).
- `MaviSkeleton`: `LastLineWidth` works with `FullWidth` (#249), screen readers skip the placeholders (#250), and a
  circle stays round in a narrow row (#265).
- `MaviSpinnerEqualizer`: `Scale` works (#247).
- `MaviToastr`: toasts without `CreatedAt` keep their order (#252), and a toast that nothing closes shows no progress
  bar (#253).

### Dependencies

- HtmlSanitizer moves to 11.0.103.

## 1.3.0 (2026-12-17)

### Added

- Three theme tokens for the tables, in `maviray.material.theme.css`, which an app can override like any other theme
  color (#194): `--theme-table-header` (#F7F7F5) is the background of a table's header and footer,
  `--theme-on-table-header` (#59636E) is the text on it, at 5.7:1, and `--theme-table-border` (#D8DEE4) is the table's
  outline and its lines.

### Changed

- `MaviInMemoryTable` and `MaviCssGridTable` have a header and a footer that stand apart from the rows (#194). The
  header, its filter row included, and the footer have the `--theme-table-header` background. Column titles are small,
  semibold, uppercase and letter-spaced, and they and the footer's text are in `--theme-on-table-header`.
- The tables' outline and the lines under the titles, under the filters and between rows are `--theme-table-border`,
  darker than the #F0F0F0 and #E3E3E3 lines before. `MaviCssGridTable` no longer draws a 2px line above its footer.
- The tables' menu buttons, the table's and each row's, darken on hover (`--theme-default-three`) and more while
  pressed (`--theme-default-four`). Their hover was lighter than the header and than a hovered row, so it didn't show.

## 1.2.3 (2026-12-14)

### Fixed

- Pressing Escape in a field of a `MaviDrawer` or `MaviDialog` no longer loses what was just typed (#188). A text,
  number or date field, or a `MaviTextArea`, that isn't `Immediate` sends its value when it loses focus, but Escape
  closed the drawer or dialog first: the drawer's `CanClose`, or the dialog's button handler, saw the value from before
  the typing. Escape now sends the field's value first, as a click on the × does, and focus stays in the field when the
  drawer stays open. An Escape that closes an open list still closes only the list.

## 1.2.2 (2026-12-14)

### Fixed

- A scrolling container, such as `MaviDrawer`'s body or a scrolling table, no longer cuts off the popup of a
  `MaviDropdown`, `MaviMultiSelect`, `MaviAutoComplete` or `MaviDatePicker`, `MaviInputDate`'s included (#174). Each
  places its popup from its field with fixed coordinates, as `MaviDropDownMenu` and the tables' menus do: below the
  field, or above it when the room below is smaller than the popup and the room above is larger.
- A popup taller than the room on its side is cut to that room and scrolls inside, so its last items stay reachable. An
  open popup follows its field while the page or a container scrolls, when the window resizes and when the popup's own
  size changes, such as an autocomplete's list while you type.
- A list keeps its field's width. The calendar keeps its own width, lines up with the field's left edge, and moves left
  where it would pass the window's right edge. In a window narrower than the calendar, it is narrowed to the window and
  scrolls sideways.
- If an input's script fails, the input logs a warning and keeps working, with its popup inside its container as
  before, where a scrolling container can cut it off. As with the menus, an ancestor with a `transform`, `filter` or
  `contain` that hides its overflow can still cut a popup off.
- Known limitation: on Blazor Server, a popup shows for about one round trip where it used to, below its field inside
  its container, before it moves into place. The menus do the same.

## 1.2.1 (2026-12-14)

### Changed

- The packages' code is the same as in 1.2.0. This release updates only how they are built and tested: the publish
  workflow uses newer versions of its GitHub Actions, and the tests use `Microsoft.Extensions.TimeProvider.Testing`
  11.1.0.

## 1.2.0 (2026-12-14)

### Added

- `MaviDrawer`, a modal side panel, in `Maviray.Blazor.Components.Material.Components.Feedback`. It slides in from the
  right edge, or from the left with `Side="DrawerSide.Left"`, where `DrawerSide` is in
  `Maviray.Blazor.Components.Core.Enums`. It has a fixed header with the heading and a close button, a body that
  scrolls, and an optional fixed footer (`FooterContent`). Like `MaviDialog`, it is a native `<dialog>` opened as a
  modal dialog: focus stays inside it, and goes back to where it was when the drawer closes.
- The close button, Escape, a click on the backdrop (with `CloseOnBackdropClick`) and a close the browser makes by
  itself ask `CanClose`, so an app can ask before it discards changes. `Hide()` always closes, and `OnClosed` is raised
  once per close. While `Busy`, a spinner covers the body and the drawer ignores those requests.
- Dialogs and toasts opened inside the drawer show above it. With reduced motion the drawer doesn't slide. The sample
  app has a Drawer page.
- Known limitation: a dropdown or date picker near the bottom of the drawer's body opens cut off until the body is
  scrolled (#174).

## 1.1.3 (2026-12-14)

### Fixed

- `MaviTabNavBar` applies `Class` to its tab list, the element that already takes `Id` and `Style`, after its own
  classes. Before, it ignored `Class`, so an app couldn't space or restyle the bar through it.

## 1.1.2 (2026-12-14)

### Fixed

- `MaviTabNavBar`: the tab bar no longer shows a vertical scrollbar a pixel tall at its right end. Since 0.4.0 every
  tab bar had one, even when all its tabs fit. The tabs hang 1px below the bar, so the selected tab's underline covers
  the bar's line, and the bar, which scrolls sideways, could also scroll up and down by that pixel. The bar keeps its
  height and look, and when the tabs don't fit, the line runs under every tab as the bar scrolls.
- The tabs now sit in a `div` inside the tab list, and that `div` draws the line. An app rule that selects the tabs as
  direct children of the tab list (`[role="tablist"] > [role="tab"]`) needs updating, and a workaround such as
  `[role="tablist"] { padding-bottom: 1px; }` is no longer needed.

## 1.1.1 (2026-12-13)

### Fixed

- `MaviDropdown`, `MaviMultiSelect` and `MaviAutoComplete`: the active option in an open list shows its 2px outline only
  after a key opens the list or moves the option, the way `:focus-visible` works for focus. Before, mouse users saw it
  too: opening a list, or getting autocomplete results, outlined an option right against the popup's border, so the
  list looked double-bordered. With the mouse, no option has an outline, as in 0.3.x, and the active option shows only
  its background color.

## 1.1.0 (2026-12-13)

### Added

- The six spinners are back: `MaviSpinner`, `MaviSpinnerEqualizer`, `MaviSpinnerGrid`, `MaviSpinnerRoller`,
  `MaviSpinnerStar` and `MaviSpinnerStarRotate`, in `Maviray.Blazor.Components.Material.Components.Spinner`. They have
  their pre-1.0 look, names and parameters, so markup written for 0.x works unchanged. `MaviProgressCircular` and
  `MaviProgressLinear` stay as they are, and the dialog and table overlays still use them. The sample app has a
  Spinners page again.
- Compared with 0.x, the spinners:
  - have an accessible name, "Loading" by default, which `AriaLabel` changes;
  - pass `Id`, `Class`, `Style` and other attributes to their root element;
  - keep moving at a third of the speed when the user asks for reduced motion;
  - show Tertiary, Accent and Highlight in their own colors instead of grey;
  - apply `Scale` in every culture (a decimal comma used to leave them at full size);
  - start the equalizer's bars out of step, as intended, and draw a Large equalizer's label at 14px.

## 1.0.3 (2026-12-13)

### Fixed

- `MaviInputDate`: picking a date in the calendar after typing a date the field couldn't read now also clears the error
  shown by `ValidationMessage` and `ValidationSummary`. Before, the message stayed until something else updated the
  form.

## 1.0.2 (2026-12-13)

### Fixed

- `MaviDropdown`, `MaviMultiSelect` and `MaviAutoComplete`: an `aria-label` or `aria-labelledby` the app passes names
  the field again, as it did before 1.0. Since 1.0 the field's visible label named it instead, so in a table a screen
  reader read the same short label in every row. The field's option list now has the same name as the field.

## 1.0.1 (2026-12-13)

### Fixed

- `MaviCheckbox`, `MaviSwitch` and `MaviRadioGroupItem`: in a layout that scrolls an inner element, clicking one of
  these controls low on the page scrolled the whole page out of view and left it blank. The control's hidden input now
  stays inside its label.

## 1.0.0 (2026-12-13)

The first stable release. It makes the components usable with the keyboard and screen readers, merges near-duplicate
components, and takes every color from role tokens. It has breaking changes: the
[migration guide](docs/migration-1.0.md) lists every API, visual and behavior change.

### Upgrade notes

Check these when you update an app:

- **Merged components.**
  - `MaviIcon` replaces `MaviIconOnline`, `MaviIconSolid` and `MaviIconMini`. Its `IconName` uses the Heroicons names.
  - `MaviInputNumber<TValue>` replaces the eight number inputs.
  - `MaviInputDate<TValue>` replaces `MaviInputDateNullable`.
  - `MaviInputString` with `ConvertEmptyToNull` replaces `MaviInputStringNullable`.
  - `MaviSwitch` replaces `MaviToggle`, and `MaviRadioGroup` replaces `MaviRadioButton`.
  - `MaviProgressCircular` and `MaviProgressLinear` replace the six spinners.
- **Change callbacks.** `ValueChanged` and `@bind-Value` replace `SwitchStatusChange`, `ToggleStatusChange`,
  `CheckBoxStatusChange` and `SliderValueChanged`. `MaviRadioGroup.ValueChanged` receives the value itself.
- **App setup.**
  - Load the Inter font (weights 400 to 700): it replaces Lato as the UI font.
  - The LineIcons stylesheet is no longer needed.
  - Link the library stylesheet first and your app's own Tailwind build after it.
- **Components keep their own state.** These components no longer write their own parameters, so a parent re-render no
  longer resets what they show:
  - the text fields;
  - `MaviRadioGroup`, `MaviSlider` and `MaviDatePicker`;
  - `MaviAlert` and `WysiwygEditor`.

  Code that read a shown value back through `@ref` now gets the parameter the app set.
- **Text fields show their own error text.** Remove a separate `<ValidationMessage>` for them, or set
  `ShowErrorText="false"`.
- **Menu items with `NavigateTo` are links.** In `MaviDropDownMenu` and `MaviMenuVertical` they navigate by themselves,
  so an `ItemClicked` handler must not navigate for them too.
- **Removed and renamed API.**
  - `MaviMaterialInputBase.SetThemeColors()` and its color fields are removed.
  - The `Tailwind.Theme.NavLink` color recipes are removed.
  - `TableParameters.DisplaySelectColumn` and `TableParameters.SortOrder` are removed.
  - `MaviDialogBaseParameters.SpinnerSize` is renamed `ProgressSize`.
  - `MaviToastr` and `MaviToastNotification` move to `Maviray.Blazor.Components.Material.Components.Feedback`.

### Accessibility

- Every focusable control shows the same 2px focus outline. Text fields show focus with their own 2px border.
- These components follow the WAI-ARIA Authoring Practices and work with the keyboard:
  - `MaviDropdown`, `MaviMultiSelect` and `MaviAutoComplete` are comboboxes.
  - The date picker is a dialog with a grid of days.
  - `MaviDropDownMenu` and the tables' menus are menu buttons.
  - The tabs move with the arrow keys.
  - `MaviDialog` is a native modal `<dialog>`. It keeps focus inside while open and returns focus to the control that
    opened it.
- `MaviMenuVertical` is a navigation landmark made of real links and buttons.
- The stylesheet honors the reduced-motion setting.

### Look and feel

- Every color role has six tokens: fill, fill hover, on, text, tonal and on tonal. Their contrast is checked, and the
  components take their colors from them.
- `ThemeColorScheme` gains Tertiary, Accent and Highlight.
- Inter is the UI font. Button labels are semibold, and buttons are 32, 40 and 48px high.
- Toasts show above an open dialog, where they can be clicked and screen readers announce them.

### Fixed

- These parameters had no effect and now work:
  - `MaviDialog.CloseOnBackdropClick`;
  - the tables' pagination texts;
  - `MaviInMemoryTable`'s `Striped` and `Condensed`;
  - the tables' loading overlay settings.
- `MaviCssGridTable` now applies a `Condensed` change made after its first render.
- `MaviSlider` works under cultures that use a decimal comma.
- A script that fails to load, times out or is called after dispose no longer ends a Blazor Server circuit. The
  component logs it or ignores it.

### Dependencies

- The packages depend on ASP.NET Core 10.0.16. It fixes a high-severity denial-of-service advisory in
  `Microsoft.Extensions.Validation` (GHSA-rqwp-67g9-2w53).
- HtmlSanitizer moves to 11.0.88.

## 0.4.0 (2026-12-13)

No code changes: the same code as 1.0.0. The 1.0.0 release was published as 0.4.0 by mistake, minutes before it was
published again as 1.0.0. Use 1.0.0.

## 0.3.2 (2026-12-10)

### Fixed

- WysiwygEditor: while the editor starts, `GetContentAsync()`, the toolbar's Save and code view use the `Content` the
  editor was given. They read the still-empty editing area, so a save in that moment stored empty content and cleared
  the bound value. Leaving the editing area in that moment no longer clears it either.

## 0.3.0 (2026-12-08)

No code changes: the same code as 0.2.12. This release was meant to be 0.2.13 and got a new minor version by mistake.

## 0.2.12 (2026-12-08)

### Fixed

- Date inputs: a read-only field's calendar button is disabled and gray, as on a disabled field. It opened the calendar
  and let the user pick a new date.

## 0.2.11 (2026-11-14)

No code changes.

- The packages declare their license with the `MIT` license expression, so package feeds show it. `LICENSE.txt` still
  ships in each package, and the copyright reads 2025-2026.
- The package README describes the components and how to install the packages from GitHub Packages.
- The Claude Code skills for using these libraries ship as the `maviray-material` plugin.

## 0.2.10 (2026-11-11)

### Upgrade notes

Check these when you update an app:

- **Text, number and date inputs update their bound value on change, not on every keystroke.** The value is applied when
  the user leaves the field or presses Enter, like Blazor's built-in inputs. Set `Immediate="true"` on an input that
  must update while typing. `MaviTextArea` keeps live updates while `ShowCharacterCount` is on.
- **Validation runs once per change** instead of on every keystroke.
- **Lifecycle traces log at Debug** (they logged at Information). With `EnableLifecycleLogging` on, set the `Maviray`
  log category to Debug to see them.
- **`WysiwygEditor` sanitizes HTML** going into and out of the editor with HtmlSanitizer. Links it inserts must be
  http(s), mailto, tel or relative URLs. To change the sanitizer policy, register your own `Ganss.Xss.IHtmlSanitizer`
  in DI.
- **Blazor WebAssembly Release builds now trim these libraries** (they are marked trimmable). Run a Release publish of
  your WebAssembly app once and click through it.
- **`IconSolidType.DocumentCheckSolid` renders an icon** (it rendered nothing).

### Look and feel

- Dropdown and MultiSelect option lists have a thin gray scrollbar. The components already used these scrollbar classes,
  but Tailwind didn't generate them until 4.3.
- Icon buttons center their icon.
- A focused read-only field shows the accent label, icon and 2px outline again.
- Floating labels and focus styling come from CSS, so text inputs and AutoComplete no longer make a server round-trip
  on focus and blur.
- The default sans-serif font stack is unchanged: Tailwind 4.3 changed its default, and the stylesheets keep the 4.1
  one.

### Fixed

- Tabs: `OnTabClick` fired once per earlier re-render of the parent; it now fires once per click.
- Inputs: removed inputs detach from the `EditContext` (each input leaked a handler; date inputs leaked two).
- Numeric and date inputs format with `CurrentCulture` instead of `CurrentUICulture`; negative numbers no longer render
  blank in cultures such as sv-SE.
- AutoComplete: stale search results are dropped, and an endless render loop in hidden containers is gone.
- Toastr: auto-dismiss timers are cancelled when the component is disposed.
- Tables: enum columns show `[Display]` names; the global search refilters; filtering returns to page 1; the table
  re-renders when the parent passes new parameters; `long` values beyond the `int` range sort correctly; missing cells
  and null values sort after all values when ascending (first when descending, which reverses the order).
- Popups listen for outside clicks only while open.
- Date inputs: trimming reports no warnings for their JavaScript callbacks.

### Performance

- Inputs send far fewer events to the server (change-based binding, CSS focus styling).
- `CssManager.Combine` gains a `params ReadOnlySpan<string?>` overload that allocates only its result; the array
  overload uses it.
- Icons are looked up with a switch instead of reflection, and their path lists are built once.
- Tables look cells up by column key (`MaviTableRow.GetCell`), compute sort keys once per row, and render row menus only
  while open.

### Dependencies

- Microsoft.AspNetCore.Components, Components.Forms, Components.Web, Microsoft.JSInterop and
  Microsoft.Extensions.Logging.Abstractions 10.0.15.
- HtmlSanitizer 11.0.26.
- The stylesheets are built with Tailwind CSS 4.3.5 and @tailwindcss/typography 0.5.20. They ship prebuilt in the
  packages, so apps install nothing.

### Building this repository

- Shared library settings live in `src/Directory.Build.props`, and package versions in `Directory.Packages.props`.
- The .NET analyzers run at level 10.0, and warnings fail the build.
- The Tailwind CSS builds only when its inputs change, including in Visual Studio. `-p:SkipTailwindBuild=true` builds
  without Node.js and uses the committed CSS.
