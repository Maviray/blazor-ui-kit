# An id on every component — Design

**Date:** 2027-01-02 · **Status:** approved · **Follows:** the review of all 52 components on the same day

## Intent

Every component puts one id on its element, so labels, scripts, tests and styles can point at it. The id is unique
without any work by the app, and the app can set its own ahead of time. Ids of parts inside a component are out of scope.

The review found two gaps:

- `MaviValidationMessage` accepts an `Id` and doesn't render it. `MaviDatePicker` and `MaviTablePagination` have no `Id`.
- A null or blank `Id`, such as a variable that isn't set yet, replaces the generated one. The component then has no id or
  an empty one. Ids built from it, such as `-button`, repeat on a page with two menus.

## Decisions

- **D1. A null or blank `Id` counts as not set.** The `Id` getter returns the generated id then. It is generated once per
  component, so it stays the same across renders and comes back when an app clears its own id.
- **D2. The rule lives where `Id` is declared:** `MaviComponentBase`, `MaviInputBase` and `MaviLink`, which derives from
  Blazor's `NavLink`. Components that only changed the prefix of the generated id override `IdPrefix` instead of `Id`.
- **D3. `MaviDatePicker` and `MaviTablePagination` derive from `MaviComponentBase`,** as the docs already say of every
  component. Their `Id`, `Class` and `Style` go on the root. `Title` shows no tooltip, as on other containers.
- **D4. A form field's id stays on its control,** because its label points there.
- **D5. A test covers every component the library exports,** found by reflection, so a new one can't ship without an id.

## Unchanged

- `MaviInMemoryTable` keeps its id on the `table` element: apps may use it there.
- A `MaviTab` and a `MaviTabContent` in a tab bar keep the ids built from the bar's and the tab's.
- `MaviErrorHandler` shows its content without an element of its own, and `MaviFieldShell` is a part of the fields. Neither
  gets an id.

## Approaches

1. **In the `Id` getter of the base classes (chosen).** One place, and every use of `Id` sees the same value, events and
   ids built from it included.
2. **In `OnParametersSet` of the base classes.** Several components override it without calling the base, so they would
   miss it.
3. **In each component's markup.** About 50 places, and a new component can forget it.
