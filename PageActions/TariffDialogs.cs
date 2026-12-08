using Microsoft.Playwright;
using NUnit.Framework;
using System.Text.RegularExpressions;

namespace CW2.PlaywrightTests.PageActions;

/// <summary>
/// Handles the tariff messages ("Tariefsoort" question, "Tarief: Geen geldig tarief gevonden") that RentWise can show
/// at unpredictable moments and that block every further click.
/// </summary>
internal static class TariffDialogs
{
    private static readonly Regex Answer = new("^(Ja|Yes|OK)$");

    private static ILocator Dialogs(IPage page) =>
        page.Locator("dxbl-modal-dialog").Filter(new() { HasTextRegex = new Regex("tarief", RegexOptions.IgnoreCase) });

    /// <summary>Lets Playwright answer a visible tariff message before every action on the page.</summary>
    public static Task RegisterHandlerAsync(IPage page)
    {
        ILocator tariefDialog = Dialogs(page)
            .Filter(new() { Has = page.GetByRole(AriaRole.Button, new() { NameRegex = Answer }) });
        return page.AddLocatorHandlerAsync(tariefDialog.First, async dialog =>
        {
            ILocator button = dialog.GetByRole(AriaRole.Button, new() { NameRegex = Answer }).First;
            TestContext.Out.WriteLine($"Answering {(await button.InnerTextAsync()).Trim()}: {(await dialog.InnerTextAsync()).Trim()}");
            await button.ClickAsync();
        }, new() { NoWaitAfter = true });
    }

    /// <summary>
    /// Lets the registered tariff handler close a pending message before the next field is changed.
    /// </summary>
    public static async Task WaitUntilClosedAsync(IPage page, int timeoutMs = 500)
    {
        ILocator dialog = Dialogs(page).First;
        try
        {
            await dialog.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = timeoutMs });
        }
        catch (TimeoutException)
        {
            return;
        }
        await Assertions.Expect(dialog).ToBeHiddenAsync();
    }

    public static async Task FillAndLeaveAsync(ILocator field, string value, bool mayShowMessage)
    {
        await field.FillAsync(value);
        await field.PressAsync("Tab");
        if (mayShowMessage)
            await WaitUntilClosedAsync(field.Page);
    }
}
