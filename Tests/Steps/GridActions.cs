using Microsoft.Playwright;
using NUnit.Framework;

namespace CreateLeaseContract.Tests.Steps;

internal static class GridActions
{
    public static async Task FilterAsync(ILocator filter, string value)
    {
        await filter.FillAsync(value);
        await filter.PressAsync("Enter");
    }

    public static async Task<int> ColumnIndexAsync(ILocator grid, string header)
    {
        ILocator columnHeader = grid.GetByRole(AriaRole.Columnheader, new() { Name = header, Exact = true });
        await Assertions.Expect(columnHeader).ToHaveCountAsync(1);

        // DOM cellIndex includes helper columns, so header and data positions stay aligned.
        return await columnHeader.EvaluateAsync<int>("th => th.cellIndex");
    }

    public static async Task<ILocator> CellAsync(ILocator row, string header)
    {
        ILocator grid = row.Locator("xpath=ancestor::dxbl-grid[1]");
        int cellIndex = await ColumnIndexAsync(grid, header);
        ILocator cells = row.Locator(":scope > td, :scope > th");
        Assert.That(await cells.CountAsync(), Is.GreaterThan(cellIndex),
            $"Row has no cell at position {cellIndex} for column '{header}'.");
        return cells.Nth(cellIndex);
    }

    public static async Task<string> CellTextAsync(ILocator row, string header)
    {
        ILocator cell = await CellAsync(row, header);
        string text = (await cell.InnerTextAsync()).Trim();
        TestContext.Out.WriteLine($"Column '{header}': '{text}'");
        return text;
    }
}
