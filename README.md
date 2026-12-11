# CW2.PlaywrightTests

Automated tests for the CarWise (CW2) web modules with Reqnroll, NUnit and Playwright.

## Contents

- `Features/`: one feature file per CW2 module (AccountWise, Bedrijfsparameters, Beheer, CRM, LeaseWise, RentWise, Wagenpark).
- `StepDefinitions/`: one step class per module (`<Module>Steps`), plus `CommonSteps` for steps that are not specific to one module.
  Reqnroll steps are global: a step in any class can be used in every feature, so module-specific steps need module-specific wording.
  All step classes derive from `StepDefinitionsBase` and use its `Page`, which follows the active browser tab (`ActivePage`).
- `PageActions/`: reusable Playwright helpers without steps (`GridActions`, `NavigationActions`, `TariffDialogs`, `RentWiseActions`).
- `Models/`: data recorded during a scenario (`Offerte`, shared `MobilityTransaction` for reservations and agreements, and their enums).
- `Support/`: `PlaywrightHooks` starts and stops a Chromium browser per scenario and registers the `ActivePage`.
- `HelperTests/`: fast NUnit tests of the page actions against fake HTML; they do not need a running CW2.

## Build and test

```powershell
dotnet build
dotnet test                                                # all tests (CW2 must be running on https://localhost:7095)
dotnet test --filter "FullyQualifiedName~HelperTests"      # only the helper tests, no CW2 needed
```

## Module navigation

`I navigate to LeaseWise Activiteiten in the modules` opens the module, collapses
`Algemeen`, expands `Activiteiten`, and clicks that group's `Startpagina`.
The heading then shows `LeaseWise · Activiteiten`. The `Algemeen` suffix opens
that group's `Startpagina`; without a suffix, the module's default navigation
state is preserved.

When opening RentWise's `Beschikbare auto's`, navigation waits for the first
vehicle. If the application error banner appears during that navigation, the
test clicks `Herladen`, waits for the page to reload, and retries navigation once. Errors during form editing
are not automatically reloaded, so in-progress changes are not discarded.
The `@reloadEmptyForm` scenario tag enables the same recovery for `Toevoegen`
immediately after navigating to `Reserveringen` or `Overeenkomsten` (an
intervening heading check is allowed). Any other intervening step disables it.
Use the tag only when no unsaved changes can be lost on reload.

For explicit menu navigation, open the module without a suffix, use
`I close Algemeen` to collapse that group, then
`I open Activiteiten -> Leaseoffertes in the main menu`. Each group in the path
is expanded before the final item is clicked. Closing an already collapsed group
does not reopen it.

## Reading grid cells

Use `GridActions.CellTextAsync(row, "Kenteken")` to read a cell by its column name.
The helper looks up the exact header inside the row's nearest `dxbl-grid`, not
across the whole page. It uses the header's DOM position, including helper
columns, so column reordering does not require changing the callers.
Missing or duplicate headers and missing data cells fail explicitly; an existing
empty cell still returns an empty string. `GridActions.ColumnIndexAsync` shares
the same header lookup for operations that need a column index.

For filters applied with Enter, use `GridActions.FilterAsync(filter, value)`.
The caller supplies the filter input locator, scoped to its grid or popup where
needed. This helper only fills and submits the filter; callers still identify
and wait for their own results. Quotations match number and licence plate,
reservations match number, and creditor selection matches the requested code.

## RentWise reservation conditions

Reservation and agreement steps share one transaction model per scenario.
Planning fields and vehicle selection are scoped to the visible Planning panel;
selecting a vehicle records its registration, which is checked against the input value.
Table assertions compare the displayed renter, registration, and category with that model.

Scenario 03 selects `Basis Soort` from the table and the first valid `Basis Eenheid`
offered by its lookup list, recording the actual unit in the reservation model.
Available units depend on the selected vehicle; `MAAND20` is not assumed.
The test waits for each selected code's resolved description before continuing,
because resolving Soort can reset Eenheid to a default value. Tariff popups are
closed only by the registered locator handler, avoiding competing close actions.

After saving, `I store the reservation number` opens the `Planning` tab if needed and waits
for the `Nummer` input to contain digits. It reads the input value (not its text
content) and stores it as an integer for the reservation table's number filter.

## Vehicle creditor updates

Scenario 05 records the edited vehicle's licence plate. `I save the vehicle and
refresh Wagenpark` waits for the editor to close, refreshes the Wagenpark region,
and waits for that vehicle's Standplaats to match the value selected in the editor.
Only then does the final assertion compare it with the scenario's expected value.
This replaces a fixed sleep and prevents an old matching value from passing the
assertion before the newly selected creditor's location appears.
