using CreateLeaseContract.Tests.Steps;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace CreateLeaseContract.Tests;

public class RentWiseReservationTests : PageTest
{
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

        int nummer = await StepDefinitionsRentWise.ReadReservationNumberAsync(Page);

        Assert.That(nummer, Is.EqualTo(554));
    }
}
