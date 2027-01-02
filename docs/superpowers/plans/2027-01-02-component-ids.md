# Component Ids Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task, and maviray-engineering:csharp-style before writing C#. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Every component renders one id on its element: the app's own, or a generated one while the app's is null or blank.

**Architecture:** The `Id` getters in the base classes fall back to an id generated once per component. Three components
start to render it. A reflection test holds every exported component to the rule.

**Tech Stack:** .NET 10, Blazor, bUnit 2, xUnit v3, AwesomeAssertions.

**Spec:** `docs/superpowers/specs/2027-01-02-component-ids-design.md`. D1–D5 refer to its decisions.

## Global Constraints

- Branch `feature/component-ids`, cut from `develop`. Nothing is committed before the owner approves.
- New files are UTF-8 with a BOM and LF line endings. Existing files keep what they have.
- No parameter is removed or renamed. Generated ids keep their prefixes, such as `button_`.

## Review Focus

- An id that arrives later: the generated id gives way to it, and returns when it is cleared (`GeneratedId_StaysTheSame`).
- Two components without an id on one page share none, inner ids included (`TwoWithoutAnId_ShareNoId`).
- An id of only spaces counts as blank (`BlankId_CountsAsNotSet`).
- Ids built from a blank `Id`, such as `-button`, don't appear (`BlankId_CountsAsNotSet`).
- A radio group with an empty `Id` keeps its radio buttons in one group (`RadioGroup_WithABlankId_IsStillOneGroup`).

### Task 1: A blank id counts as not set

**Files:**
- Test: `tests/Maviray.Blazor.Components.Material.Tests/Components/ComponentIdTests.cs` (new)
- Modify: `MaviComponentBase.cs` and `MaviInputBase.cs` in Core; `MaviLink.razor`, `MaviButtonBase.cs`,
  `MaviButtonGroup.razor`, `MaviRadioGroup.razor`, `MaviRadioGroupItem.razor`, `MaviSlider.razor` and
  `MaviTabNavBar.razor` in Material

**Interfaces:**
- Produces: `protected virtual string IdPrefix` on `MaviComponentBase`, empty by default.

- [ ] Write `ComponentIdTests` with the four tests named above and `CustomId_IsOnTheComponent`. Its components are all
  exported types that declare `BuildRenderTree`, except `MaviErrorHandler` and `MaviFieldShell<>`.
- [ ] Run it. Every blank case fails, and `CustomId_IsOnTheComponent` fails for the three components of Task 2 only.
- [ ] Change the three `Id` getters, and replace the six overrides of `Id` with `IdPrefix`.
- [ ] Run it. Only the three components of Task 2 still fail.

### Task 2: The three components without an id

**Files:**
- Modify: `MaviValidationMessage.razor`, `MaviDatePicker.razor`, `MaviTablePagination.razor`

- [ ] Put `id="@Id"` on the message of `MaviValidationMessage`.
- [ ] Derive the other two from `MaviComponentBase`, with `Id`, `Class` and `Style` on the root. Drop the date picker's own
  `Logger`.
- [ ] Add a test that `Class` and `Style` reach the root of both, and `Title` doesn't.
- [ ] Run the library tests. All pass.

### Task 3: Docs and checks

- [ ] Update `CHANGELOG.md` and the plugin references (`SKILL.md`, `inputs-forms.md`, `tables.md`).
- [ ] Inspect the changed files with ReSharper until no finding is left, then run both test projects.
- [ ] Check the sample app in Chrome: no blank or repeated id on any page.
