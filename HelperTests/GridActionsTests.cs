using CW2.PlaywrightTests.PageActions;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace CW2.PlaywrightTests.HelperTests;

public class GridActionsTests : PageTest
{
    [TestCase("123")]
    [TestCase("")]
    public async Task ReplacesAndAppliesOnlyTheSelectedGridsFilter(string value)
    {
        await Page.SetContentAsync("""
            <dxbl-grid id="other">
              <input aria-label="Filter Nummer" value="untouched">
              <table><tbody><tr><td>999</td></tr></tbody></table>
            </dxbl-grid>
            <dxbl-grid id="target">
              <input aria-label="Filter Nummer" value="456"
                onkeydown="if (event.key === 'Enter') {
                  this.closest('dxbl-grid').querySelectorAll('tbody tr').forEach(row =>
                    row.hidden = this.value !== '' && row.cells[0].textContent !== this.value);
                }">
              <table><tbody>
                <tr><td>123</td></tr>
                <tr><td>456</td></tr>
              </tbody></table>
            </dxbl-grid>
            """);
        ILocator target = Page.Locator("#target");
        ILocator filter = target.GetByLabel("Filter Nummer", new() { Exact = true });

        await GridActions.FilterAsync(filter, value);

        await Expect(target.GetByRole(AriaRole.Cell, new() { Name = "123", Exact = true })).ToBeVisibleAsync();
        await Expect(target.Locator("tbody tr").Nth(1)).ToBeVisibleAsync(new() { Visible = value.Length == 0 });
        await Expect(Page.Locator("#other").GetByLabel("Filter Nummer")).ToHaveValueAsync("untouched");
        await Expect(Page.Locator("#other tbody tr")).ToBeVisibleAsync();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task ReadsColumnFromRowsOwnGridWithHelperAndReorderedColumns(bool reordered)
    {
        await Page.SetContentAsync("""
            <dxbl-grid>
              <table>
                <thead><tr><th>Nummer</th><th>Kenteken</th></tr></thead>
                <tbody><tr><td>999</td><td>OTHER-99</td></tr></tbody>
              </table>
            </dxbl-grid>
            <dxbl-grid id="target">
              <table>
                <thead><tr><th></th><th>Nummer</th><th>Kenteken</th></tr></thead>
                <tbody><tr><td>Expand</td><td> 123 </td><td> GSR-43-P </td></tr></tbody>
              </table>
            </dxbl-grid>
            """);
        if (reordered)
        {
            await Page.Locator("#target tr").EvaluateAllAsync<object?>("""
                rows => rows.forEach(row => row.insertBefore(row.cells[2], row.cells[1]))
                """);
        }

        var row = Page.Locator("#target tbody tr");
        string nummer = await GridActions.CellTextAsync(row, "Nummer");
        string kenteken = await GridActions.CellTextAsync(row, "Kenteken");

        Assert.Multiple(() =>
        {
            Assert.That(nummer, Is.EqualTo("123"));
            Assert.That(kenteken, Is.EqualTo("GSR-43-P"));
        });
    }

    [Test]
    public async Task ReadsEmptySignatureCellWithoutTreatingItAsMissing()
    {
        await Page.SetContentAsync("""
            <dxbl-grid>
              <table>
                <thead><tr><th>Nummer</th><th>Digitaal ondertekenen</th></tr></thead>
                <tbody><tr><td>123</td><td></td></tr></tbody>
              </table>
            </dxbl-grid>
            """);

        string signed = await GridActions.CellTextAsync(Page.Locator("tbody tr"), "Digitaal ondertekenen");

        Assert.That(signed, Is.Empty);
    }

    [Test]
    public async Task RejectsMissingDataCellInsteadOfReturningEmptyText()
    {
        await Page.SetContentAsync("""
            <dxbl-grid>
              <table>
                <thead><tr><th>Nummer</th><th>Kenteken</th></tr></thead>
                <tbody><tr><td>123</td></tr></tbody>
              </table>
            </dxbl-grid>
            """);

        await Assert.ThrowsAsync<AssertionException>(() =>
            GridActions.CellTextAsync(Page.Locator("tbody tr"), "Kenteken"));
    }
}
