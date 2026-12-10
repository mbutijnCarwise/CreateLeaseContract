using CW2.PlaywrightTests.PageActions;
using CW2.PlaywrightTests.StepDefinitions;
using CW2.PlaywrightTests.Support;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace CW2.PlaywrightTests.HelperTests;

public class RentWiseTariffTests : PageTest
{
    [Test]
    public async Task DeleteWaitsForConfirmationAndDelayedRemoval()
    {
        await Page.SetContentAsync("""
            <dxbl-grid>
              <button title="Verwijderen" onclick="document.getElementById('confirm').hidden = false">Delete</button>
              <table role="treegrid">
                <thead><tr><th>Code</th><th>Omschrijving</th></tr></thead>
                <tbody>
                  <tr id="target"><td role="gridcell">CODE1</td><td role="gridcell">Test</td></tr>
                  <tr><td role="gridcell">CODE2</td><td role="gridcell">Other</td></tr>
                </tbody>
              </table>
            </dxbl-grid>
            <dxbl-modal-dialog id="confirm" hidden>
              Tariefsoort CODE1: Het record wordt verwijderd.
              <button onclick="this.parentElement.hidden = true; setTimeout(() => document.getElementById('target').remove(), 500)">OK</button>
            </dxbl-modal-dialog>
            """);
        await TariffDialogs.RegisterHandlerAsync(Page);
        var steps = new RentWiseSteps(new ActivePage(Page));

        await steps.ICanDeleteTheNewVerhuurtariefsoort("CODE1");

        Assert.That(await Page.Locator("#target").CountAsync(), Is.Zero,
            "The deletion step must wait for the row to be removed.");
        await Expect(Page.GetByRole(Microsoft.Playwright.AriaRole.Gridcell, new() { Name = "CODE2", Exact = true }))
            .ToBeVisibleAsync();
    }
}
