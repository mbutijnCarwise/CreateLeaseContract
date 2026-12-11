using Microsoft.Playwright;
using NUnit.Framework;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CW2.PlaywrightTests.PageActions;

/// <summary>Reusable RentWise actions that are used by the RentWise steps and tested in HelperTests.</summary>
internal static class RentWiseActions
{
    public static ILocator PlanningPanel(IPage page) =>
        page.GetByRole(AriaRole.Tabpanel, new() { NameRegex = new Regex(@"^Planning\b") })
            .Filter(new() { Visible = true });

    public static async Task SelectPlanningOptionAsync(IPage page, string label, string value)
    {
        await PlanningPanel(page).GetByLabel(label, new() { Exact = true }).ClickAsync();
        await page.GetByRole(AriaRole.Option, new() { Name = value, Exact = true })
            .Filter(new() { Visible = true }).ClickAsync();
    }

    public static async Task<string> SelectLookupValueAsync(IPage page, string label, string? value = null)
    {
        ILocator field = page.GetByLabel(label, new() { Exact = true }).Filter(new() { Visible = true });
        await field.FillAsync("");
        ILocator button = field.Locator("xpath=ancestor::dxbl-input-editor[1]")
            .GetByRole(AriaRole.Button, new() { Name = $"Zoeken {label}", Exact = true });
        string? listId = await button.GetAttributeAsync("aria-controls");
        Assert.That(listId, Is.Not.Null.And.Not.Empty, $"{label} must reference its lookup list.");
        await button.ClickAsync();

        ILocator list = page.Locator($"[id='{listId}']");
        ILocator codeCell = value is not null
            ? list.GetByRole(AriaRole.Gridcell, new() { Name = value, Exact = true })
            : list.GetByRole(AriaRole.Row).Locator("td:first-child")
                .Filter(new() { HasTextRegex = new Regex(@"^\s*(?!\?\s*$)\S+\s*$") }).First;
        await Assertions.Expect(codeCell).ToBeVisibleAsync();
        string selectedValue = (await codeCell.InnerTextAsync()).Trim();
        string description = (await codeCell.Locator("xpath=ancestor::tr[1]")
            .GetByRole(AriaRole.Gridcell).Nth(1).InnerTextAsync()).Trim();
        await codeCell.DblClickAsync();
        await list.WaitForAsync(new() { State = WaitForSelectorState.Hidden });
        await Assertions.Expect(field).ToHaveValueAsync(selectedValue);

        string? descriptionId = await field.GetAttributeAsync("aria-describedby");
        Assert.That(descriptionId, Is.Not.Null.And.Not.Empty, $"{label} must reference its resolved description.");
        await Assertions.Expect(page.Locator($"[id='{descriptionId}']")).ToHaveTextAsync(description);
        TestContext.Out.WriteLine($"Resolved {label}: {selectedValue} ({description})");
        return selectedValue;
    }

    public static async Task<int> ReadReservationNumberAsync(IPage page)
    {
        ILocator nummer = page.GetByLabel("Nummer", new() { Exact = true }).Filter(new() { Visible = true });
        if (!await nummer.IsVisibleAsync())
        {
            await page.GetByRole(AriaRole.Tab, new() { NameRegex = new Regex(@"^Planning\b") })
                .Filter(new() { Visible = true }).ClickAsync();
        }
        await Assertions.Expect(nummer).ToHaveValueAsync(new Regex(@"^[0-9]+$"));
        return int.Parse(await nummer.InputValueAsync(), CultureInfo.InvariantCulture);
    }

    public static async Task SaveVehicleAndRefreshAsync(IPage page, string kenteken)
    {
        ILocator editor = page.GetByRole(AriaRole.Tabpanel).Filter(new()
        {
            Has = page.GetByRole(AriaRole.Heading, new() { Name = $"Kenteken {kenteken}", Exact = true })
        });
        ILocator standplaats = editor.GetByLabel("Standplaats", new() { Exact = true });
        await Assertions.Expect(standplaats).ToHaveValueAsync(new Regex(@"\S"));
        string selectedStandplaats = await standplaats.InputValueAsync();

        await editor.GetByRole(AriaRole.Button, new() { Name = "Opslaan en sluiten", Exact = true }).ClickAsync();
        await Assertions.Expect(editor).ToBeHiddenAsync();

        ILocator wagenpark = page.GetByRole(AriaRole.Tabpanel, new() { Name = "Wagenpark", Exact = true });
        await wagenpark.GetByRole(AriaRole.Button, new() { Name = "Ververs gegevens", Exact = true }).ClickAsync();
        ILocator row = wagenpark.GetByRole(AriaRole.Row).Filter(new()
        {
            Has = page.GetByRole(AriaRole.Gridcell, new() { Name = kenteken, Exact = true })
        });
        ILocator updatedStandplaats = await GridActions.CellAsync(row, "Standplaats");
        // Synchronize on the selected value, not the assertion's expected value, which could still be stale.
        await Assertions.Expect(updatedStandplaats).ToHaveTextAsync(selectedStandplaats);
        TestContext.Out.WriteLine($"Saved and refreshed vehicle {kenteken}: Standplaats '{selectedStandplaats}'.");
    }
}
