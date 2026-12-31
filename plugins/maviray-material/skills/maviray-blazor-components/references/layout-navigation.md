# Layout & Navigation

Surfaces (accordion, card, panel), tabs, menus, top nav bar, error handler.

---

## Surfaces  (`…Components.Surfaces`)

### MaviCard  (`MaviComponentBase`)

Titled container card.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Title` | `string?` | — | Header text (base `Title`). |
| `ChildContent` | `RenderFragment?` | — | Body (padded). |
| `Width` | `string?` | `"w-96"` | Width class. The card is never wider than its container. |
| `ElementVariant` | `ElementVariant` | `Filled` | `Filled` (the role's fill with its on color, a darker title band), `Outlined` (light body, the role's tonal border and text token), `Text` (bordered light). |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Color role (any of the twelve). |

### MaviPanel  (`MaviComponentBase`)

Bordered panel with a floating "fieldset-legend" style title.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Title` | `string?` | — | Floating label at the top-left. |
| `ChildContent` | `RenderFragment?` | — | Body. |
| `ChildContentContainerCss` | `string?` | — | Classes for the body wrapper. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Border (the role's tonal color) and label (its text token). |

### MaviAccordion + MaviAccordionItem

`MaviAccordion` owns expand/collapse state and cascades itself to its items.
`MaviAccordionItem` must be nested inside a `MaviAccordion`. Each item's header is
an `<h3>` holding a button with `aria-expanded` and `aria-controls`; the open
body is a `role="region"` labelled by it. `ColorScheme` colors only the header
text (the role's on-tonal color). In every scheme the headers are `light-one`,
the open body is white, and the border, the dividers and the line under an open
header are 1px `light-four`. There is no shadow.

**`MaviAccordion`** (`MaviComponentBase`):

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `ChildContent` | `RenderFragment?` | — | The items. |
| `AllowMultiple` | `bool` | `false` | Allow several items open at once (default: single). |
| `Dividers` | `bool` | `true` | Thin dividers between items. |
| `ColorScheme` | `ThemeColorScheme` | `Default` | Color of the header text (note: named `ColorScheme`, not `ThemeColorScheme`). |

The accordion's `Title` has no effect.

**`MaviAccordionItem`** (`MaviComponentBase`):

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Title` | `string?` | — | Summary title (base `Title`). |
| `SubTitle` | `string?` | — | Secondary summary line. |
| `Summary` | `RenderFragment?` | — | Custom summary markup instead of Title/SubTitle. |
| `ChildContent` | `RenderFragment?` | — | Expanded body. |
| `Disabled` | `bool` | `false` | |
| `DefaultExpanded` | `bool` | `false` | Start open. |
| `ExpandedChanged` | `EventCallback<bool>` | — | Fires after toggle. |
| `IsLast` | `bool` | `false` | Leaves out the divider under the item. The accordion's last item has none either way. |
| `IsFirst` | `bool` | `false` | Obsolete, has no effect. |

```razor
<MaviAccordion ColorScheme="ThemeColorScheme.Primary" AllowMultiple="false">
    <MaviAccordionItem Title="Shipping" DefaultExpanded="true">
        Shipping details…
    </MaviAccordionItem>
    <MaviAccordionItem Title="Billing" SubTitle="Card on file">
        Billing details…
    </MaviAccordionItem>
</MaviAccordion>
```

---

## Tabs  (`…Components.Tabs`)

Compose `MaviTabNavBar` (owns the shared `MaviTabContext`, cascaded) with
`MaviTab` buttons, and pair each tab with a `MaviTabContent` panel keyed by tab id.

The tabs follow the WAI-ARIA APG tabs pattern with automatic activation:
`MaviTabNavBar` is a `role="tablist"`, each `MaviTab` a
`<button type="button" role="tab">` (so it never submits a form) with
`aria-selected`, `aria-controls` and a roving `tabindex`, and `MaviTabContent`
a `role="tabpanel"` labelled by its tab. The list is one tab stop; Left/Right
move to and select the previous/next enabled tab (wrapping), Home/End the
first/last; disabled tabs are skipped. The selected tab's text and its 2px
indicator use the role's text token, and the bar scrolls sideways when its
tabs don't fit. Element ids: the tab button is `{NavBarId}-tab-{Id}` and the
panel `{NavBarId}-panel-{Id}`; the tab's `Id` stays its key.

The tab bar's `Id`, `Class` and `Style` go on the tab list, `Class` after the
bar's own classes, so `Class` spaces or restyles the bar. The `Title` of
`MaviTabNavBar` and of `MaviTabContent` has no effect. The tabs sit in a
`div` inside the tab list that draws the bar's line, so a CSS rule for the tabs
selects `[role="tablist"] [role="tab"]`, not `[role="tablist"] > [role="tab"]`.

**`MaviTabNavBar`** (`MaviComponentBase`):

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `ChildContent` *(required)* | `RenderFragment` | — | The `MaviTab`s. |
| `Context` | `MaviTabContext` | the bar's own | The state shared with the tabs and panels. Create one and give it to the bar and its panels, one context per bar. |
| `InitialActiveTabId` | `string?` | — | Tab selected on first render. |
| `ElementSize` | `ElementSize` | `Regular` | Cascaded to tabs. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Cascaded accent. |
| `OnTabClick` | `EventCallback<TabClickEventArgs>` | — | Fires once per tab click or arrow-key move with the selected tab id (parent re-renders don't add duplicate calls). |

**`MaviTab`** (`MaviComponentBase`): a tab button.

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `Title` | `string?` | — | Tab label. |
| `Icon` | `string?` | — | Leading icon CSS class. |
| `Disabled` | `bool` | `false` | |
| `ShowTitleOnBreakpoint` | `ScreenSizeBreakpoint?` | `null` (always shown) | Hide the title below this breakpoint (icon-only on small screens; give such a tab an `Icon`). |
| `Id` | `string?` | GUID | The tab's key — reference it from `MaviTabContent.BoundToTabId` and `InitialActiveTabId`. The button's element id is `{NavBarId}-tab-{Id}`. |

**`MaviTabContent`** (`MaviComponentBase`): shows its `ChildContent` only when its
tab is active.

| Parameter | Type | Purpose |
|-----------|------|---------|
| `BoundToTabId` | `string?` | The `MaviTab.Id` this panel belongs to. |
| `Context` | `MaviTabContext?` | The nav bar's context, passed explicitly (panels don't receive it by cascade). |
| `ChildContent` | `RenderFragment?` | Panel content. |

```razor
<MaviTabNavBar Context="_tabs" InitialActiveTabId="tab-a" ThemeColorScheme="ThemeColorScheme.Primary">
    <MaviTab Id="tab-a" Title="Overview" Icon="lni lni-home-2" />
    <MaviTab Id="tab-b" Title="Details" />
</MaviTabNavBar>

<MaviTabContent BoundToTabId="tab-a" Context="_tabs">Overview…</MaviTabContent>
<MaviTabContent BoundToTabId="tab-b" Context="_tabs">Details…</MaviTabContent>

@code {
    private readonly MaviTabContext _tabs = new();
}
```

A panel follows the selected tab by itself. `Context="_navBar?.Context"` with
`@ref="_navBar"` on the bar works too, but the reference is set after the first
render, so those panels show only once the page renders again (an `OnTabClick`
handler on the bar, even an empty one, renders it at each selection).

> `MaviTabContext` (cascaded) carries `SelectedTabId`, `ElementSize`,
> `ThemeColorScheme`; clicking a tab sets `SelectedTabId` and raises `OnTabClicked`.

---

## Menus  (`…Components.Menus`)

### MaviMenuVertical  (`MenuBase` : `MaviComponentBase`)

Collapsible vertical sidebar menu. Items are pulled from a delegate and may be
flat items or expandable groups. Collapses/expands in response to a
`CircuitStateService` button event (`ElementConstants.Button.TOGGLE_SIDE_NAV_BAR`).

It is navigation: a `<nav id="{Id}" aria-label="{AriaLabel}">` holding a list;
`Class` and `Style` go on the `nav`, and the menu's `Title` has no effect.
An item with `NavigateTo` is a real link (`<a href>`) that navigates by itself;
any other item is a `<button type="button">`, and a group is a button with
`aria-expanded` and `aria-controls` naming its sub-list. The active link
carries `aria-current="page"`: the item with `Selected` set, or, while none is,
the link whose path matches the current page (it follows
`NavigationManager.LocationChanged`). Items are ordinary tab stops (no arrow
keys). A `Disabled` item is muted, carries `aria-disabled="true"`, has no
`href` and ignores clicks, so `ItemClicked` doesn't fire; it stays a tab stop.
A disabled group stays closed. `Hidden` items are not shown, nor is a group
whose items are all hidden (`Hidden` is on `MenuItemBase`, not `IMenuItem`, so
an app's own `IMenuItem` type is always shown). When collapsed, each item's text stays in the DOM as `sr-only`, so
items keep their names. In `DarkMode` it sets `--mavi-focus-color` to
light-one, so the focus outline stays visible on its dark surface.

It injects `ICircuitStateService` (`Maviray.Blazor.Components.Core.Services`),
which `AddMaviComponents()` does **not** register; without it rendering throws
`Cannot provide a value for property 'CircuitStateService'`. Register it in each
project that renders the menu:

```csharp
builder.Services.AddScoped<ICircuitStateService, CircuitStateService>();
```

To toggle the menu from a button elsewhere (e.g. a hamburger in `TopNavBar`),
inject the same service and call
`ReportClick(ElementConstants.Button.TOGGLE_SIDE_NAV_BAR)` (`ElementConstants` is in
`Maviray.Blazor.Components.Core.Constants`).

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `PullMenuItems` | `Func<Task<IEnumerable<IMenuItem>>>?` | — | Async source of menu items. |
| `ElementSize` | `ElementSize` | `Regular` | Icon/label sizing. |
| `DarkMode` | `bool` | `false` | Dark palette (and a light focus outline). |
| `AriaLabel` | `string` | `"Main"` | Names the `<nav>`; give each menu on a page its own. |
| `HighLightColorHex` | `string?` | — | Highlight color for the selected item (hex). |
| `ItemClicked` | `EventCallback<MenuItem>` | — | Fires when a (non-group, not disabled) item is clicked, links included. A link navigates by itself, so the handler must not call `NavigationManager.NavigateTo` for an item with `NavigateTo` (it would navigate twice). |

**Method:** `Task Refresh()` — re-pull items and re-render.

Item model (`…Components.Menus`): `MenuItem : MenuItemBase : IMenuItem` with
`Title, Icon, Key, Guid, Disabled, Selected, NavigateTo, RequireFullPageReload,
BadgeText, BadgeColor (ThemeColorScheme), Hidden`. `MenuItemGroup : MenuItemBase`
adds `Expanded` and `List<MenuItem> Items` for nested groups. A link with
`RequireFullPageReload` has `target="_top"`, so Blazor's router leaves it to
the browser, which loads the page. Clicking a link
doesn't set `Selected` (the address decides which link is current); items
without `NavigateTo` are marked `Selected` when clicked. The menu removes that
mark of its own when a link is clicked or the address becomes a link's, so the
link is current again; a `Selected` the app set stays and takes precedence. A
click on a group's header only opens or closes the group (one group is open at a
time) and changes no `Selected`; a click on an item without `NavigateTo` inside
it marks the group too. Count pills
(`BadgeText`) use the role's tonal pair, or the fill pair in `DarkMode`.

### MaviDropDownMenu  (`MenuBase` : `MaviComponentBase`)

A menu button (WAI-ARIA APG) that opens a menu of `MenuItem`s. An item with
`NavigateTo` is a real link that navigates by itself, so an `ItemClicked`
handler must not call `NavigationManager.NavigateTo` for it (it would navigate
twice); with `RequireFullPageReload` the link has `target="_top"` and the
browser loads the page. A `Disabled` item can be focused but does nothing.
A `Hidden` item is not shown. While a menu has nothing to show (no items, or all
`Hidden`), its button is disabled; the same goes for `MaviMenuPopup` without
`Items`.
Enter, Space, Down or a click opens the menu on its first item, Up on its last;
Down/Up cycle through the items, Home/End go to the ends, and typed letters jump
to the next match. An item shows its `Icon`, its `BadgeText` pill in
`BadgeColor` and, when `Selected`, an emphasis with `aria-current="true"`; the
menu doesn't set `Selected` itself. Choosing an item closes the menu and refocuses the button,
unless the handler moved the focus elsewhere (a new row's field, a dialog), which then keeps it;
Escape refocuses the button too, and Tab or an outside click closes the menu. A small script places
the open menu from its button, where a scrolling container can't clip it; a menu
taller than the room on its side is cut to that room and scrolls inside, and the
menu moves sideways to stay inside the window. The
button is `{Id}-button` and the menu `{Id}-menu`. It is drawn by `MaviMenuPopup`, which
apps can use directly with a list of `MenuPopupItem` (`Text`, `Href`,
`RequireFullPageReload`, `Disabled`, `Title`, `Icon`, `Selected`, `BadgeText`,
`BadgeColor`) and `OnItemSelected` (the chosen
index).

| Parameter | Type | Default | Purpose |
|-----------|------|---------|---------|
| `MenuItems` *(required)* | `IEnumerable<MenuItem>?` | — | The items. |
| `Title` | `string?` | — | Trigger button text (base `Title`). |
| `Width` | `string` | `"w-48"` | Trigger width. |
| `DropDownWidth` | `string` | `"w-64"` | Menu width. |
| `DisplayIcons` | `bool` | `false` | Show a chevron: down while closed, up while open. |
| `IconCollapsed` / `IconExpanded` | `string?` | `null` | An app's own icon font classes in place of the bundled chevrons. |
| `ShowIconAsTitle` | `bool` | `false` | Render a round icon-only button, named by `Title`. |
| `IconCss` | `string?` | — | Icon font classes of the icon in the round button. |
| `ElementSize` | `ElementSize?` | `null` | Size of the round button, as on `MaviButtonIcon`: Small (w-8), Regular (w-10), Large (w-14). Unset: 36px. |
| `ElementVariant` | `ElementVariant?` | `null` | Look of the round button, as on `MaviButtonIcon`: `Filled, Outlined, Text`. Unset: a grey fill. |
| `ThemeColorScheme` | `ThemeColorScheme` | `Default` | Color of an `ElementVariant`; the grey button has none. |
| `TrimToLength` | `int` | 30 | Truncate item titles (with "…"). |
| `DropDownHorizontalAlightment` | `ElementHorizontalAlignment` | `Left` | Menu alignment. |
| `ItemClicked` | `EventCallback<MenuItem>` | — | Fires with the chosen item (never a disabled one), links included. A link navigates by itself, so don't navigate here for an item with `NavigateTo`. |

```razor
<MaviDropDownMenu Title="Actions" MenuItems="_actions" ItemClicked="OnAction" />

@* Beside small text icon buttons, such as a table row's: the same look, in a box as wide as the button *@
<MaviDropDownMenu Title="More" MenuItems="_actions" ItemClicked="OnAction" Width="w-fit"
                  ShowIconAsTitle="true" IconCss="lni lni-menu-kebab-1"
                  ElementSize="ElementSize.Small" ElementVariant="ElementVariant.Text" />
```

---

## TopNavBar  (`…Components.NavBars`, `NavBarBase` : `MaviComponentBase`)

A three-slot top app bar (left / center / right). It has no background of its
own: give it one with `Class`. On a dark bar, also set
`[--mavi-focus-color:var(--theme-light-one)]` so the shared focus outline stays
visible on it.

| Parameter | Type | Purpose |
|-----------|------|---------|
| `LeftContent` / `CenterContent` / `RightContent` | `RenderFragment?` | The three regions (space-between layout). |
| `Class`, `Style`, `Id` | | As base. |
| `Title` | | Has no effect. |

```razor
<TopNavBar Class="h-14 px-4 bg-(--theme-dark-nine) text-(--theme-light-one) [--mavi-focus-color:var(--theme-light-one)]">
    <LeftContent><span class="font-heading">MyApp</span></LeftContent>
    <RightContent><MaviButtonIcon Icon="lni lni-user-4" /></RightContent>
</TopNavBar>
```

---

## MaviErrorHandler  (`…Components.ErrorHandlers`, inherits `ErrorBoundary`)

A root error boundary. Wrap the app's routed content in it: on an unhandled
exception it logs the error and shows a friendly message plus a primary **Home**
button that recovers and navigates to `/`. Use in the layout/`Routes` around
`@Body`/`RouteView`.

| Member | Purpose |
|--------|---------|
| `ChildContent` | Content to guard (inherited from `ErrorBoundary`). |
| `RecoverAndRedirectToHome()` | Recovers the boundary and navigates home (wired to the Home button). |

```razor
<MaviErrorHandler>
    <Router AppAssembly="typeof(Program).Assembly">…</Router>
</MaviErrorHandler>
```
