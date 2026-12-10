using CW2.PlaywrightTests.PageActions;
using CW2.PlaywrightTests.StepDefinitions;
using CW2.PlaywrightTests.Support;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace CW2.PlaywrightTests.HelperTests;

public class RentWiseReservationTests : PageTest
{
    [Test]
    public async Task SelectsReservationWithoutFuelColumnAndUsesSharedCopyButton()
    {
        await Page.SetContentAsync("""
            <section role="tabpanel" aria-label="Reserveringen">
              <button onclick="document.getElementById('clicked').textContent = 'clicked'">Kopieren reservering</button>
              <span id="clicked"></span>
              <dxbl-grid>
                <table role="treegrid">
                  <thead><tr><th>Categorie</th><th>Categorie omschrijving</th><th>Nummer</th><th>Kenteken</th></tr></thead>
                  <tbody>
                    <tr role="row" data-visible-index="0">
                      <td role="gridcell">A</td><td role="gridcell">A-klasse</td><td role="gridcell">570</td><td role="gridcell">HKJ-46-R</td>
                    </tr>
                    <tr role="row" data-visible-index="1">
                      <td role="gridcell">A</td><td role="gridcell">A-klasse</td><td role="gridcell">571</td><td role="gridcell">HKJ-46-R</td>
                    </tr>
                  </tbody>
                </table>
              </dxbl-grid>
            </section>
            """);
        var activePage = new ActivePage(Page);
        var rentWiseSteps = new RentWiseSteps(activePage);
        var commonSteps = new CommonSteps(activePage);

        await rentWiseSteps.SelectFirstReservation();
        await commonSteps.ClickOnButton("Kopieren reservering");
        await rentWiseSteps.CopiedReservationIsVisibleInTheTableWithAnIncreasedReservationNummer();

        await Expect(Page.Locator("#clicked")).ToHaveTextAsync("clicked");
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task ReadsReservationInputValueAfterOpeningPlanning(bool delayedNumber)
    {
        await Page.SetContentAsync("""
            <div hidden>
              <input aria-label="Nummer" value="123">
            </div>
            <button role="tab" onclick="openPlanning()">Planning</button>
            <section id="planning" hidden>
              <label for="nummer">Nummer</label>
              <input id="nummer" readonly>
            </section>
            <script>
              function openPlanning() {
                document.getElementById('planning').hidden = false;
                if (window.delayedNumber) {
                  setTimeout(() => document.getElementById('nummer').value = '554', 200);
                }
              }
            </script>
            """);
        await Page.EvaluateAsync("""
            delayed => {
              window.delayedNumber = delayed;
              if (!delayed) document.getElementById('nummer').value = '554';
            }
            """, delayedNumber);

        int nummer = await RentWiseActions.ReadReservationNumberAsync(Page);

        Assert.That(nummer, Is.EqualTo(554));
    }
}
