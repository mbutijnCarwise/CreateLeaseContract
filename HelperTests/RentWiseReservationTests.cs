using CW2.PlaywrightTests.PageActions;
using CW2.PlaywrightTests.StepDefinitions;
using CW2.PlaywrightTests.Support;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;
using Reqnroll;

namespace CW2.PlaywrightTests.HelperTests;

public class RentWiseReservationTests : PageTest
{
    [TestCase("Reservering")]
    [TestCase("Overeenkomst")]
    public async Task SelectsFirstMatchingVehicleAndChecksVisiblePlanningValue(string transactionType)
    {
        string[] labels = ["Brandstofsoort", "Aandrijving", "Voertuigtype", "Voertuigsoort"];
        string[] values = ["Benzine", "Handmatig", "Personen < 9", "Rental"];
        string dropdowns = string.Join("", labels.Select((label, index) => $"""
            <button role="combobox" aria-label="{label}" onclick="document.getElementById('options{index}').hidden = false"></button>
            <div id="options{index}" role="listbox" hidden>
              <div role="option" onclick="this.parentElement.hidden = true">{values[index]}</div>
            </div>
            """));
        await Page.SetContentAsync($"""
            <section role="tabpanel" aria-label="Planning" hidden>
              <input aria-label="Kenteken" value="WRONG">
            </section>
            <table><tr><th>Unrelated header</th></tr></table>
            <section role="tabpanel" aria-label="Planning Niet opgeslagen">
              <label><input type="checkbox">Reservering op categorie</label>
              <label><input type="checkbox">Upgrade toegestaan</label>
              <label><input type="checkbox">Inhuur</label>
              <input aria-label="Categorie">
              <input role="combobox" aria-label="Categorie" readonly>
              {dropdowns}
              <input aria-label="Kenteken" id="kenteken" readonly disabled>
              <dxbl-grid>
                <table role="treegrid">
                  <thead><tr><th>Categorie</th><th>Kenteken</th></tr></thead>
                  <tbody>
                    <tr><td role="gridcell">B</td><td role="gridcell">WRONG-01</td></tr>
                    <tr ondblclick="setTimeout(() => document.getElementById('kenteken').value = 'TEST-01', 100)">
                      <td role="gridcell">A</td><td role="gridcell">TEST-01</td>
                    </tr>
                    <tr><td role="gridcell">A</td><td role="gridcell">WRONG-02</td></tr>
                  </tbody>
                </table>
              </dxbl-grid>
            </section>
            """);
        var steps = new RentWiseSteps(new ActivePage(Page));
        var table = new Table("Huurder", "ReserveringOpCategorie", "UpgradeToegestaan", "Inhuur",
            "Categorie", "Brandstofsoort", "Aandrijving", "Voertuigtype", "Voertuigsoort");
        table.AddRow("renter", "false", "true", "false", "A", "Benzine", "Handmatig", "Personen", "Rental");

        await steps.FillInTheReservationFields(transactionType, table);
        await steps.DoubleClickFirstAvailableCar();
        await steps.TheKentekenFieldShouldBeFilledIn();

        await Expect(Page.Locator("#kenteken")).ToHaveValueAsync("TEST-01");
        await Expect(Page.GetByLabel("Upgrade toegestaan")).ToBeCheckedAsync();
    }

    [TestCase("")]
    [TestCase("ascending")]
    [TestCase("descending")]
    public async Task SortsVisibleColumnFromAnyInitialState(string initialSort)
    {
        await Page.SetContentAsync("""
            <table role="treegrid" hidden><thead><tr><th role="columnheader" aria-sort="ascending">Nummer</th></tr></thead></table>
            <table role="treegrid"><thead><tr><th role="columnheader" id="number" onclick="this.setAttribute('aria-sort',
                this.getAttribute('aria-sort') === 'ascending' ? 'descending' : 'ascending')">Nummer</th></tr></thead></table>
            """);
        if (initialSort.Length > 0)
            await Page.Locator("#number").EvaluateAsync("(el, value) => el.setAttribute('aria-sort', value)", initialSort);

        await new RentWiseSteps(new ActivePage(Page)).ISortTheTableBasedOnTheReservationNumber("Nummer");

        await Expect(Page.Locator("#number")).ToHaveAttributeAsync("aria-sort", "descending");
    }

    [Test]
    public async Task ReadsAlreadyVisibleNumberWithoutRequiringPlanningTab()
    {
        await Page.SetContentAsync("""<input aria-label="Nummer" value="554" readonly>""");

        Assert.That(await RentWiseActions.ReadReservationNumberAsync(Page), Is.EqualTo(554));
    }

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
