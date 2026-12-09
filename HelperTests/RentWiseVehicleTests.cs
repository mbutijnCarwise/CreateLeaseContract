using CW2.PlaywrightTests.PageActions;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace CW2.PlaywrightTests.HelperTests;

public class RentWiseVehicleTests : PageTest
{
    [TestCase("Old location")]
    [TestCase("New location")]
    public async Task SaveAndRefreshWaitsForSelectedLocationOnTheEditedVehicle(string selectedLocation)
    {
        await Page.SetContentAsync("""
            <section role="tabpanel" id="editor">
              <h1>Kenteken TEST-01</h1>
              <input aria-label="Standplaats">
              <button onclick="setTimeout(() => {
                document.getElementById('editor').remove();
                document.getElementById('fleet').hidden = false;
              }, 150)">Opslaan en sluiten</button>
            </section>
            <button onclick="throw new Error('Wrong refresh button')">Ververs gegevens</button>
            <section role="tabpanel" aria-label="Wagenpark" id="fleet" hidden>
              <button onclick="setTimeout(() => {
                document.getElementById('location').textContent = selectedLocation;
              }, 200)">Ververs gegevens</button>
              <dxbl-grid>
                <table role="treegrid">
                  <thead><tr><th>Kenteken</th><th>Standplaats</th></tr></thead>
                  <tbody>
                    <tr><td role="gridcell">OTHER-02</td><td role="gridcell">Other location</td></tr>
                    <tr><td role="gridcell">TEST-01</td><td role="gridcell" id="location">Old location</td></tr>
                  </tbody>
                </table>
              </dxbl-grid>
            </section>
            """);
        await Page.EvaluateAsync("""
            value => {
              window.selectedLocation = value;
              document.querySelector('[aria-label=Standplaats]').value = value;
            }
            """, selectedLocation);

        await RentWiseActions.SaveVehicleAndRefreshAsync(Page, "TEST-01");

        await Expect(Page.Locator("#editor")).ToHaveCountAsync(0);
        Assert.That(await Page.Locator("#location").InnerTextAsync(), Is.EqualTo(selectedLocation),
            "The save-and-refresh operation must not return while the old location is still displayed.");
        string otherLocation = await GridActions.CellTextAsync(
            Page.GetByRole(AriaRole.Row).Filter(new()
            {
                Has = Page.GetByRole(AriaRole.Gridcell, new() { Name = "OTHER-02", Exact = true })
            }), "Standplaats");
        Assert.That(otherLocation, Is.EqualTo("Other location"));
    }
}
