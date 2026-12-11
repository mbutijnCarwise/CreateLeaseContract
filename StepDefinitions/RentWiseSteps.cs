using CW2.PlaywrightTests.Models;
using CW2.PlaywrightTests.PageActions;
using CW2.PlaywrightTests.Support;
using Microsoft.Playwright;
using NUnit.Framework;
using Reqnroll;
using System.Globalization;
using System.Text.RegularExpressions;

namespace CW2.PlaywrightTests.StepDefinitions;

[Binding]
public sealed class RentWiseSteps : StepDefinitionsBase
{
    private Offerte _quotation = null!;
    private MobilityTransaction _mobilityTransaction = null!;
    private (int Nummer, string Kenteken, string Categorie, string CategorieOmschrijving)? _sourceReservation;
    private string? _editedVehicleKenteken;

    public RentWiseSteps(ActivePage page) : base(page)
    {
    }

    [Given(@"^I have navigated to (.*) in the sub menu of Verhuuractiviteiten$")]
    public async Task NavigateToVerhuuractiviteitenSubMenu(string subItem)
    {
        await NavigateToRentWise();

        if (subItem == "Beschikbare auto's")
        {
            ILocator firstVehicle = Page.GetByRole(AriaRole.Tabpanel, new() { Name = subItem, Exact = true })
                .GetByRole(AriaRole.Treegrid).Locator("tbody tr[role='row'][data-visible-index] td[data-field='kenteken']").First;
            await NavigationActions.NavigateWithErrorReloadAsync(Page, () => OpenVerhuuractiviteitenSubMenuAsync(subItem), firstVehicle);
        }
        else
        {
            await OpenVerhuuractiviteitenSubMenuAsync(subItem);
        }

        if (ActivePage.AllowEmptyFormRecovery && (subItem == "Reserveringen" || subItem == "Overeenkomsten"))
            ActivePage.PendingEmptyFormNavigation = (subItem, () => OpenVerhuuractiviteitenSubMenuAsync(subItem));
    }

    private async Task OpenVerhuuractiviteitenSubMenuAsync(string subItem)
    {
        // Right after the RentWise tab opens, the server may not handle the menu click yet, so the click can be lost.
        // Click again until the sub menu item appears.
        ILocator menuItem = Page.GetByRole(AriaRole.Navigation).GetByText("Verhuuractiviteiten", new() { Exact = true }).First;
        ILocator subMenuItem = Page.GetByRole(AriaRole.Tab, new() { Name = subItem, Exact = true }).First;
        const int maxAttempts = 5;
        for (int attempt = 1; ; attempt++)
        {
            try
            {
                await menuItem.ClickAsync(new() { Timeout = 10000 });
                await Assertions.Expect(subMenuItem).ToBeVisibleAsync(new() { Timeout = 5000 });
                break;
            }
            catch (Exception ex) when (ex is PlaywrightException or TimeoutException)
            {
                if (attempt == maxAttempts)
                {
                    string screenshot = Path.Combine(TestContext.CurrentContext.WorkDirectory, $"navigation-stuck-{DateTime.Now:HHmmss}.png");
                    await Page.ScreenshotAsync(new() { Path = screenshot, FullPage = true });
                    TestContext.AddTestAttachment(screenshot, "Page when the sub menu item did not appear");
                    TestContext.Out.WriteLine($"Screenshot: {screenshot}");
                    TestContext.Out.WriteLine(await Page.Locator("body").AriaSnapshotAsync());
                    throw;
                }
                TestContext.Out.WriteLine($"Sub menu item '{subItem}' not shown after opening Verhuuractiviteiten (attempt {attempt}); trying again.");
            }
        }
        await subMenuItem.ClickAsync();
    }

    [Given(@"^I have navigated to (.*) in the sub menu of Algemeen$")]
    public async Task NavigateToAlgemeenSubMenu(string subItem)
    {
        await NavigateToRentWise();

        ILocator menuItem = Page.GetByRole(AriaRole.Navigation).GetByText("Algemeen", new() { Exact = true }).First;
        await menuItem.ClickAsync();

        ILocator subMenuItem = Page.GetByRole(AriaRole.Link, new() { Name = subItem, Exact = true }).First;
        await subMenuItem.ClickAsync();

        ILocator header = Page.Locator("h1:visible").First;

        await Assertions.Expect(header).ToContainTextAsync(subItem.Trim());
    }

    private async Task NavigateToRentWise()
    {
        ActivePage.Page = await Page.RunAndWaitForPopupAsync(() => Page.GetByRole(AriaRole.Link, new() { Name = "RentWise" }).ClickAsync());
        await TariffDialogs.RegisterHandlerAsync(Page);
    }

    private Task CloseMessageDialogsAsync() => TariffDialogs.WaitUntilClosedAsync(Page);

    [When(@"^I fill in these remaining quotation fields:$")]
    public async Task FillInTheseFields(Table table)
    {
        Assert.That(table.Rows, Has.Count.EqualTo(1), "Expected one quotation data row.");
        var columns = table.Rows[0];

        _quotation = new(
            columns["Huurder"],
            columns["Datum opvolging"],
            columns["Datum/tijd vertrek"],
            columns["Datum/tijd retour"],
            Enum.Parse<Categorie>(columns["Categorie"], true),
            "",
            int.Parse(columns["Te rijden kilometers"], CultureInfo.InvariantCulture),
            decimal.Parse(columns["Aanbetaling"], CultureInfo.InvariantCulture),
            decimal.Parse(columns["Waarborg"], CultureInfo.InvariantCulture),
            columns["Opmerking"],
            columns["Soort"],
            columns["Eenheid"]);

        (string Label, string Value)[] fields =
        {
            ("Huurder", _quotation.Huurder),
            ("Datum opvolging", _quotation.DatumOpvolging),
            ("Datum/tijd vertrek", _quotation.DatumTijdVertrek),
            ("Datum/tijd retour", _quotation.DatumTijdRetour),
            ("Categorie", _quotation.Categorie.ToString()),
            ("Te rijden kilometers", _quotation.TeRijdenKilometers.ToString(CultureInfo.InvariantCulture)),
            ("Aanbetaling", _quotation.Aanbetaling.ToString(CultureInfo.InvariantCulture)),
            ("Waarborg", _quotation.Waarborg.ToString(CultureInfo.InvariantCulture)),
            ("Opmerking", _quotation.Opmerking),
            ("Soort", _quotation.Soort),
            ("Eenheid", _quotation.Eenheid)};

        foreach ((string label, string value) in fields)
        {
            ILocator field = Page.GetByLabel(label, new() { Exact = true });
            bool mayShowMessage = TariffFields.Contains(label);
            if (DropdownFields.Contains(label))
            {
                // Soort and Eenheid exist for both Basis and Verlenging; the first one is Basis.
                await field.First.ClickAsync();
                await Page.GetByRole(AriaRole.Option, new() { Name = value, Exact = true }).ClickAsync();
                await CloseMessageDialogsAsync();
            }
            else if (label.StartsWith("Datum/tijd"))
            {
                // The label only points at the date input; the time is a separate input next to it.
                (string date, string time) = SplitDateTime(value);
                await FillAndLeaveAsync(field, date, mayShowMessage);
                await FillAndLeaveAsync(TimeInputOf(field), time, mayShowMessage);
            }
            else
            {
                await FillAndLeaveAsync(field, value, mayShowMessage);
            }
        }

        ILocator kentekenField = Page.GetByLabel("Kenteken", new() { Exact = true })
            .Filter(new() { Visible = true }).First;
        _quotation.Kenteken = await SelectFirstKentekenOptionAsync(kentekenField);
    }

    private async Task<string> SelectFirstKentekenOptionAsync(ILocator field)
    {
        await field.FillAsync("");
        if (await field.GetAttributeAsync("aria-expanded") != "true")
        {
            await field.Locator("xpath=ancestor::dxbl-combo-box[1]")
                .GetByRole(AriaRole.Button, new() { Name = "Keuzelijst openen of sluiten", Exact = true })
                .ClickAsync();
        }
        await Assertions.Expect(field).ToHaveAttributeAsync("aria-expanded", "true");

        string? dropdownId = await field.GetAttributeAsync("aria-controls");
        Assert.That(dropdownId, Is.Not.Null.And.Not.Empty, "Kenteken must reference its dropdown.");
        ILocator option = Page.Locator($"[id='{dropdownId}']")
            .GetByRole(AriaRole.Option, new() { NameRegex = KentekenOptionPattern })
            .Filter(new() { Visible = true }).First;
        await option.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        string kenteken = (await option.InnerTextAsync()).Trim();
        await option.ClickAsync();
        await field.PressAsync("Tab");
        await CloseMessageDialogsAsync();
        await Assertions.Expect(field).ToHaveValueAsync(kenteken);
        return kenteken;
    }

    private static readonly Regex KentekenOptionPattern = new(
        @"^(?=[A-Z0-9-]*[A-Z])(?=[A-Z0-9-]*[0-9])[A-Z0-9]+(?:-[A-Z0-9]+)+$");

    [When(@"^I fill in Soort: (.*) and Eenheid: (.*) in the Voorwaarden tab$")]
    public async Task FillInSoortInVoorwaardenTab(string soortInput, string eenheidInput)
    {
        // The inputs have an aria-label that includes the section ("Basis Soort", "Verlenging Soort"),
        // which overrides the visible "Soort"/"Eenheid" label.
        ILocator soort = Page.GetByLabel("Basis Soort", new() { Exact = true });
        await RentWiseActions.SelectLookupValueAsync(Page, "Basis Soort", soortInput);
        await CloseMessageDialogsAsync();

        ILocator eenheid = Page.GetByLabel("Basis Eenheid", new() { Exact = true });
        string selectedEenheid = await RentWiseActions.SelectLookupValueAsync(Page, "Basis Eenheid");
        await CloseMessageDialogsAsync();

        await Assertions.Expect(soort).ToHaveValueAsync(soortInput);
        await Assertions.Expect(eenheid).ToHaveValueAsync(selectedEenheid);
        _mobilityTransaction.Soort = soortInput;
        _mobilityTransaction.Eenheid = selectedEenheid;
    }

    [When(@"^I select the first vehicle$")]
    public async Task SelectFirstVehicle()
    {
        ILocator availableCars = Page.GetByRole(AriaRole.Tabpanel, new() { Name = "Beschikbare auto's", Exact = true });
        ILocator firstVehicle = availableCars.GetByRole(AriaRole.Treegrid).Locator("tbody tr[role='row'][data-visible-index]").First;

        ILocator nieuweReservering = availableCars.GetByRole(AriaRole.Button, new() { Name = "Nieuwe reservering", Exact = true });

        // The button is only enabled once the server has handled the row click. When the server is busy
        // (e.g. still loading the grid) the click can be lost, so click again until the button is enabled.
        const int maxAttempts = 5;
        for (int attempt = 1; ; attempt++)
        {
            await firstVehicle.Locator("td[data-field='kenteken']").ClickAsync();
            try
            {
                await Assertions.Expect(nieuweReservering).ToBeEnabledAsync(new() { Timeout = 3000 });
                break;
            }
            catch (PlaywrightException) when (attempt < maxAttempts)
            {
                TestContext.Out.WriteLine($"'Nieuwe reservering' not enabled after selecting the first vehicle (attempt {attempt}); clicking again.");
            }
        }

        async Task<string> VehicleValueAsync(string field)
        {
            ILocator cell = firstVehicle.Locator($"td[data-field='{field}']");
            await Assertions.Expect(cell).Not.ToBeEmptyAsync();
            return (await cell.InnerTextAsync()).Trim();
        }

        string categorieText = await VehicleValueAsync("categorieId");
        if (!Enum.TryParse(categorieText, ignoreCase: true, out Categorie categorie) || !string.Equals(categorie.ToString(), categorieText, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Unknown vehicle category: '{categorieText}'.");

        string kenteken = await VehicleValueAsync("kenteken");
        string autoOmschrijving = await VehicleValueAsync("cOmschrijving");
        string fuelText = await VehicleValueAsync("brandstofSoort");

        if (!Enum.TryParse(fuelText, ignoreCase: true, out Brandstof brandstof) || !Enum.IsDefined(brandstof))
            throw new InvalidOperationException($"Unknown vehicle fuel type: '{fuelText}'.");

        _mobilityTransaction = new MobilityTransaction("mbu_debiteur", categorie, autoOmschrijving, brandstof)
        {
            Kenteken = kenteken
        };
    }

    [When(@"^I store the reservation number$")]
    public async Task StoreReservationNumber()
    {
        _mobilityTransaction.Nummer = await RentWiseActions.ReadReservationNumberAsync(Page);
        TestContext.Out.WriteLine($"New mobility transaction number: {_mobilityTransaction.Nummer}");
    }

    // Fields whose change makes the application determine the tariff again (PagePrijsberekeningWaarden),
    // which can show a "Tarief" message. Other fields need no wait for a message.
    private static readonly HashSet<string> TariffFields = ["Huurder", "Datum/tijd vertrek", "Datum/tijd retour", "Categorie", "Kenteken", "Soort", "Eenheid"];

    private static readonly HashSet<string> DropdownFields = ["Soort", "Eenheid"];

    private static Task FillAndLeaveAsync(ILocator field, string value, bool mayShowMessage) =>
        TariffDialogs.FillAndLeaveAsync(field, value, mayShowMessage);

    private static ILocator TimeInputOf(ILocator dateField) =>
        dateField.Locator("xpath=../..").Locator("input").Nth(1);

    private static (string Date, string Time) SplitDateTime(string value)
    {
        string[] parts = value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        Assert.That(parts, Has.Length.EqualTo(2), $"Expected 'dd-MM-yyyy HH:mm' but got '{value}'.");
        return (parts[0], parts[1]);
    }

    [When(@"^I double-click the top digitally unsigned vehicle agreement$")]
    public async Task DoubleClickTopUnsignedAgreement()
    {
        ILocator grid = Page.Locator("dxbl-grid").Filter(new()
        {
            Has = Page.GetByRole(AriaRole.Columnheader, new() { Name = "Digitaal ondertekenen", Exact = true })
        });
        int nummerIndex = await GridActions.ColumnIndexAsync(grid, "Nummer");
        int signedIndex = await GridActions.ColumnIndexAsync(grid, "Digitaal ondertekenen");

        // The grid loads its rows asynchronously; wait until real data (an agreement number) is shown.
        ILocator nummerCells = grid.Locator($"tbody tr > td:nth-child({nummerIndex + 1})");
        await nummerCells.Filter(new() { HasTextRegex = new Regex(@"^\s*\d+\s*$") }).First
            .WaitForAsync(new() { State = WaitForSelectorState.Visible });

        IReadOnlyList<ILocator> rows = await grid.Locator("tbody tr").AllAsync();
        foreach (ILocator row in rows)
        {
            ILocator cells = row.Locator("td");
            if (await cells.CountAsync() <= signedIndex)
                continue;

            string nummer = await GridActions.CellTextAsync(row, "Nummer");
            string signed = await GridActions.CellTextAsync(row, "Digitaal ondertekenen");
            if (nummer.Length == 0 || signed.Length != 0)
                continue;

            TestContext.Out.WriteLine($"Opening unsigned agreement {nummer}");
            await cells.Nth(signedIndex).DblClickAsync();
            return;
        }

        Assert.Fail("No digitally unsigned agreement found in the loaded rows of Overeenkomsten.");
    }

    [When(@"^I open Category (.*)$")]
    public async Task OpenCategory(string category)
    {
        ILocator categorieRow = Page.GetByRole(AriaRole.Row).Filter(new() { Has = Page.GetByText($"Categorie: {category}", new () { Exact = true }) });
        await categorieRow.GetByRole(AriaRole.Button).ClickAsync();
    }

    [When(@"^I select the Crediteur with Code (.*)$")]
    public async Task SelectCrediteurWithCode(string code)
    {
        ILocator filter = Page.GetByLabel("Filter Code", new() { Exact = true })
            .Filter(new() { Visible = true });

        await GridActions.FilterAsync(filter, code);

        ILocator result = Page.GetByRole(AriaRole.Gridcell, new() { Name = code, Exact = true })
            .Filter(new() { Visible = true });
        await result.DblClickAsync();
        await Assertions.Expect(filter).ToBeHiddenAsync();
        await Assertions.Expect(Page.GetByLabel("Crediteur", new() { Exact = true }))
            .ToHaveValueAsync(code);
    }

    [When(@"^I rightclick on the first vehicle in Category (.*) and select Wijzigen$")]
    public async Task RightClickAndSelectWijzigen(string category)
    {
        ILocator firstRow = FindUpdatedCrediteurRow(category);
        _editedVehicleKenteken = await GridActions.CellTextAsync(firstRow, "Kenteken");

        await firstRow.ClickAsync(new() { Button = MouseButton.Right });
        await Page.GetByRole(AriaRole.Menuitem, new() { Name = "Wijzigen", Exact = true }).ClickAsync();
    }

    [When(@"^I save the vehicle and refresh Wagenpark$")]
    public async Task SaveVehicleAndRefresh()
    {
        Assert.That(_editedVehicleKenteken, Is.Not.Null.And.Not.Empty, "No vehicle has been opened for editing.");
        await RentWiseActions.SaveVehicleAndRefreshAsync(Page, _editedVehicleKenteken!);
    }

    [When(@"^I select the first reservation$")]
    public async Task SelectFirstReservation()
    {
        ILocator reservations = Page.GetByRole(AriaRole.Tabpanel, new() { Name = "Reserveringen", Exact = true });
        ILocator firstReservation = reservations.GetByRole(AriaRole.Treegrid).Locator("tbody tr[role='row'][data-visible-index]").First;

        await firstReservation.ClickAsync();

        _sourceReservation = (
            int.Parse(await GridActions.CellTextAsync(firstReservation, "Nummer"), CultureInfo.InvariantCulture),
            await GridActions.CellTextAsync(firstReservation, "Kenteken"),
            await GridActions.CellTextAsync(firstReservation, "Categorie"),
            await GridActions.CellTextAsync(firstReservation, "Categorie omschrijving"));
    }

    [When(@"^I delete the new verhuurtariefsoort with code (.*)$")]
    public async Task ICanDeleteTheNewVerhuurtariefsoort(string code)
    {
        ILocator grid = Page.Locator("dxbl-grid").Filter(new()
        {
            Visible = true,
            Has = Page.GetByRole(AriaRole.Columnheader, new() { Name = "Code", Exact = true })
        });
        await Assertions.Expect(grid).ToHaveCountAsync(1);

        int codeColumn = await GridActions.ColumnIndexAsync(grid, "Code");
        ILocator codeCell = grid.Locator($"tbody tr > td:nth-child({codeColumn + 1})")
            .Filter(new()
            {
                Visible = true,
                HasTextRegex = new Regex($@"^\s*{Regex.Escape(code)}\s*$")
            });
        await Assertions.Expect(codeCell).ToHaveCountAsync(1);

        await codeCell.Locator("xpath=..").ClickAsync();

        ILocator deleteButton = Page.GetByTitle("Verwijderen", new() { Exact = true })
            .Filter(new() { Visible = true });
        await Assertions.Expect(deleteButton).ToHaveCountAsync(1);
        await deleteButton.ClickAsync();
        await Assertions.Expect(codeCell).ToHaveCountAsync(0);
    }

    [When(@"^I sort the table based on (.*) in descending order$")]
    public async Task ISortTheTableBasedOnTheReservationNumber(string columnName)
    {
        ILocator header = Page.GetByRole(AriaRole.Columnheader, new() { Name = columnName, Exact = true })
            .Filter(new() { Visible = true });
        for (int attempt = 0; attempt < 3; attempt++)
        {
            if (string.Equals(await header.GetAttributeAsync("aria-sort"), "descending", StringComparison.OrdinalIgnoreCase))
                return;

            await header.ClickAsync();
            try
            {
                await Assertions.Expect(header).ToHaveAttributeAsync("aria-sort", "descending", new() { Timeout = 3000 });
                return;
            }
            catch (PlaywrightException) when (attempt < 2)
            {
                TestContext.Out.WriteLine($"Column '{columnName}' is not descending after click {attempt + 1}; trying the next sort state.");
            }
        }
    }

    [When(@"^I fill in the (.*) fields in Planning$")]
    public async Task FillInTheReservationFields(string mobilityTransactionType, Table table)
    {
        Assert.That(table.Rows, Has.Count.EqualTo(1), "Expected one Planning data row.");
        var row = table.Rows[0];

        string huurder = row["Huurder"];
        bool reserveringOpCategorie = bool.Parse(row["ReserveringOpCategorie"]);
        bool upgradeToegestaan = bool.Parse(row["UpgradeToegestaan"]);
        bool inhuur = bool.Parse(row["Inhuur"]);
        Categorie categorie = Enum.Parse<Categorie>(row["Categorie"], ignoreCase: true);
        Brandstof brandstof = Enum.Parse<Brandstof>(row["Brandstofsoort"], ignoreCase: true);
        Aandrijving aandrijving = Enum.Parse<Aandrijving>(row["Aandrijving"], ignoreCase: true);
        VoertuigType voertuigType = Enum.Parse<VoertuigType>(row["Voertuigtype"], ignoreCase: true);
        VoertuigSoort voertuigSoort = Enum.Parse<VoertuigSoort>(row["Voertuigsoort"], ignoreCase: true);

        ILocator planning = RentWiseActions.PlanningPanel(Page);
        await planning.GetByLabel("Reservering op categorie", new() { Exact = true }).SetCheckedAsync(reserveringOpCategorie);
        await planning.GetByLabel("Upgrade toegestaan", new() { Exact = true }).SetCheckedAsync(upgradeToegestaan);
        await planning.GetByLabel("Inhuur", new() { Exact = true }).SetCheckedAsync(inhuur);
        await planning.GetByRole(AriaRole.Textbox, new() { Name = "Categorie", Exact = true }).FillAsync(categorie.ToString());
        await RentWiseActions.SelectPlanningOptionAsync(Page, "Brandstofsoort", brandstof.ToString());
        await RentWiseActions.SelectPlanningOptionAsync(Page, "Aandrijving", aandrijving.ToString());
        await RentWiseActions.SelectPlanningOptionAsync(Page, "Voertuigtype", VoertuigTypeText(voertuigType));
        await RentWiseActions.SelectPlanningOptionAsync(Page, "Voertuigsoort", voertuigSoort.ToString());

        _mobilityTransaction = new MobilityTransaction(huurder, categorie, "", brandstof)
        {
            Aandrijving = aandrijving,
            VoertuigType = voertuigType,
            VoertuigSoort = voertuigSoort,
            Kenteken = ""
        };
    }

    private static string VoertuigTypeText(VoertuigType voertuigType)
    {
        return voertuigType switch
        {
            VoertuigType.Personen => "Personen < 9",
            VoertuigType.Groepsvervoer => "Groepsvervoer > 9",
            VoertuigType.Bedrijfswagen1 => "Bedrijfswagen < 3500 4W",
            VoertuigType.Bedrijfswagen2 => "Bedrijfswagen < 3500 > 4W",
            VoertuigType.Vrachtwagen => "Vrachtwagen > 3500 GVW",
            VoertuigType.Trekker => "Trekker > 3500 GVW",
            _ => voertuigType.ToString(),
        };
    }

    [When(@"^I filter on (.*)$")]
    public async Task FilterReserveringen(string filterOption)
    {
        await Page.GetByRole(AriaRole.Radio, new() { Name = filterOption, Exact = true }).CheckAsync();
    }

    [When(@"^I double click the first available car$")]
    public async Task DoubleClickFirstAvailableCar()
    {
        ILocator planning = RentWiseActions.PlanningPanel(Page);

        ILocator firstAvailableCar = planning.GetByRole(AriaRole.Treegrid)
            .GetByRole(AriaRole.Row)
            .Filter(new()
            {
                Has = Page.GetByRole(AriaRole.Gridcell,
                    new() { Name = _mobilityTransaction.Categorie.ToString(), Exact = true })
            }).First;

        ILocator kentekenCell = await GridActions.CellAsync(firstAvailableCar, "Kenteken");
        string kenteken = (await kentekenCell.InnerTextAsync()).Trim();

        TestContext.Out.WriteLine($"Kenteken of the first available car: {kenteken}");
        _mobilityTransaction.Kenteken = kenteken;
        await kentekenCell.DblClickAsync();
    }

    // Then steps
    [Then(@"^the new quotation has been given a number$")]
    public async Task TheNewQuotationHasBeenGivenANumber()
    {
        // After the first Opslaan the tab is renamed from "Toevoegen offerte" to "Wijzigen offerte {nummer}".
        ILocator title = Page.GetByRole(AriaRole.Heading, new() { NameRegex = new Regex(@"^Wijzigen offerte \d+$") });
        await title.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        string text = (await title.InnerTextAsync()).Trim();
        _quotation.Nummer = int.Parse(text["Wijzigen offerte ".Length..], CultureInfo.InvariantCulture);
        TestContext.Out.WriteLine($"New quotation number: {_quotation.Nummer}");
    }

    [Then(@"^the new added quotation is present$")]
    public async Task TheNewAddedQuotationIsPresent()
    {
        ILocator row = await FindNewQuotationRowAsync();

        string nummer = await GridActions.CellTextAsync(row, "Nummer");
        Categorie categorie = Enum.Parse<Categorie>(await GridActions.CellTextAsync(row, "Categorie"), true);
        string kenteken = await GridActions.CellTextAsync(row, "Kenteken");
        string huurder = await GridActions.CellTextAsync(row, "Huurder");
        string vertrek = await GridActions.CellTextAsync(row, "Vertrek");
        TestContext.Out.WriteLine($"List row: {nummer} | {categorie} | {kenteken} | {huurder} | {vertrek}");

        Assert.Multiple(() =>
        {
            Assert.That(nummer, Is.EqualTo(_quotation.Nummer!.Value.ToString(CultureInfo.InvariantCulture)), "Nummer");
            Assert.That(categorie, Is.EqualTo(_quotation.Categorie), "Categorie");
            Assert.That(kenteken, Is.EqualTo(_quotation.Kenteken), "Kenteken");
            // The list shows the renter's name (e.g. "mbu_debiteur"), not the code that was typed.
            Assert.That(huurder, Does.Contain(_quotation.Huurder).IgnoreCase, "Huurder");
            // The list shows only the departure date, without the time.
            Assert.That(vertrek, Is.EqualTo(SplitDateTime(_quotation.DatumTijdVertrek).Date), "Vertrek");
        });
    }

    [Then(@"^this new (.*) should be visible in the table$")]
    public async Task NewMobilityTransactionShouldBeVisibleInTheTable(string mobilityTransactionType)
    {
        ILocator row = await FindNewMobilityTransactionRowAsync();
        Assert.That(await row.CountAsync(), Is.EqualTo(1), $"The new {mobilityTransactionType} row is not visible in the table.");

        string kenteken = await GridActions.CellTextAsync(row, "Kenteken");
        string categorie = await GridActions.CellTextAsync(row, "Categorie");
        string huurder = await GridActions.CellTextAsync(row, "Huurder");

        Assert.Multiple(() =>
        {
            Assert.That(huurder, Is.EqualTo(_mobilityTransaction.Huurder).IgnoreCase, "Huurder");
            Assert.That(kenteken, Is.EqualTo(_mobilityTransaction.Kenteken), "Kenteken");
            Assert.That(categorie, Is.EqualTo(_mobilityTransaction.Categorie.ToString()).IgnoreCase, "Categorie");
        });
    }

    [Then(@"^I should see the table with all the categories$")]
    public async Task ThenIShouldSeeTheTableWithAllTheCategories()
    {
        // The grid is grouped by category; each group row shows "Categorie: <code>".
        ILocator categoryCells = Page.GetByRole(AriaRole.Tabpanel, new() { Name = "Wagenpark", Exact = true })
            .Locator("dxbl-grid tbody tr > td")
            .Filter(new() { HasTextRegex = new Regex(@"^\s*Categorie: ") });
        await Assertions.Expect(categoryCells.First).ToBeVisibleAsync();

        IReadOnlyList<string> labels = await categoryCells.AllInnerTextsAsync();
        Assert.That(labels, Is.Not.Empty, "No category rows found in Wagenpark.");
        foreach (string label in labels)
        {
            string categorie = label.Trim()["Categorie: ".Length..].Trim();
            Assert.That(Array.Exists(Enum.GetNames<Categorie>(), name => string.Equals(name.Replace('_', ' '), categorie,
                StringComparison.OrdinalIgnoreCase)), Is.True, $"Unknown category: '{label.Trim()}'");
        }
    }

    [Then(@"^the updated crediteur should be visible in the row (.*) under (.*) as (.*)$")]
    public async Task TheUpdatedCrediteurShouldBeVisibleInTheTableUnder(string category, string columnName, string expectedCrediteur)
    {
        Assert.That(_editedVehicleKenteken, Is.Not.Null.And.Not.Empty, "No vehicle has been opened for editing.");
        ILocator row = Page.GetByRole(AriaRole.Tabpanel, new() { Name = "Wagenpark", Exact = true })
            .GetByRole(AriaRole.Row)
            .Filter(new() { Has = Page.GetByRole(AriaRole.Gridcell, new() { Name = category, Exact = true }) })
            .Filter(new() { Has = Page.GetByRole(AriaRole.Gridcell, new() { Name = _editedVehicleKenteken!, Exact = true }) });
        ILocator standplaats = await GridActions.CellAsync(row, columnName);
        await Assertions.Expect(standplaats).ToHaveTextAsync(expectedCrediteur);
    }

    [Then(@"^the new verhuurtariefsoort with code (.*) and description (.*) should be visible in the table$")]
    public async Task TheNewVerhuurtariefsoortShouldBeVisibleInTheTable(string code, string description)
    {
        ILocator grid = Page.Locator("dxbl-grid").Filter(new() { Visible = true, Has = Page.GetByRole(AriaRole.Columnheader, new() { Name = "Code", Exact = true }) });
        await Assertions.Expect(grid).ToHaveCountAsync(1);

        int codeColumn = await GridActions.ColumnIndexAsync(grid, "Code");
        ILocator codeCell = grid.Locator($"tbody tr > td:nth-child({codeColumn + 1})").Filter(new() {Visible = true, HasTextRegex = new Regex($@"^\s*{Regex.Escape(code)}\s*$") });
        await Assertions.Expect(codeCell).ToHaveCountAsync(1);

        ILocator row = codeCell.Locator("xpath=..");
        ILocator descriptionCell = await GridActions.CellAsync(row, "Omschrijving");
        await Assertions.Expect(descriptionCell).ToHaveTextAsync(description);
    }

    [Then(@"^I no longer see the new verhuurtariefsoort with code (.*) in the table$")]
    public async Task INoLongerSeeTheNewVerhuurtariefsoortInTheTable(string code)
    {
        ILocator row = Page.GetByRole(AriaRole.Row).Filter(new() { Has = Page.GetByRole(AriaRole.Gridcell, new() { Name = code, Exact = true }) });
        await Assertions.Expect(row).ToHaveCountAsync(0);
    }

    [Then(@"^the copied reservation should be visible in the table with a reservation Nummer that is increased by one$")]
    public async Task CopiedReservationIsVisibleInTheTableWithAnIncreasedReservationNummer()
    {
        Assert.That(_sourceReservation.HasValue, Is.True, "No source reservation was selected.");
        var source = _sourceReservation!.Value;
        int expectedNummer = source.Nummer + 1;
        ILocator row = Page.GetByRole(AriaRole.Row).Filter(new() { Has = Page.GetByRole(AriaRole.Gridcell, new() { Name = expectedNummer.ToString(CultureInfo.InvariantCulture), Exact = true }) });
        await Assertions.Expect(row).ToHaveCountAsync(1);

        Assert.That(await GridActions.CellTextAsync(row, "Nummer"), Is.EqualTo(expectedNummer.ToString(CultureInfo.InvariantCulture)), "Nummer");
        Assert.That(await GridActions.CellTextAsync(row, "Kenteken"), Is.EqualTo(source.Kenteken), "Kenteken");
        Assert.That(await GridActions.CellTextAsync(row, "Categorie"), Is.EqualTo(source.Categorie), "Categorie");
        Assert.That(await GridActions.CellTextAsync(row, "Categorie omschrijving"), Is.EqualTo(source.CategorieOmschrijving), "Categorie omschrijving");
    }

    [Then(@"^I should see the validation message: (.*)$")]
    public async Task IShouldSeeTheValidationMessage(string message)
    {
        ILocator validationMessage = Page.GetByText(message, new() { Exact = true });
        await Assertions.Expect(validationMessage).ToBeVisibleAsync();
    }

    [Then(@"^the kenteken field should be filled in$")]
    public async Task TheKentekenFieldShouldBeFilledIn()
    {
        ILocator planning = RentWiseActions.PlanningPanel(Page);
        ILocator kentekenField = planning.GetByLabel("Kenteken", new() { Exact = true }).Filter(new() { Visible = true });

        Assert.That(_mobilityTransaction.Kenteken, Is.Not.Null.And.Not.Empty, "No vehicle has been selected.");
        await Assertions.Expect(kentekenField).ToHaveValueAsync(_mobilityTransaction.Kenteken);
    }

    private ILocator FindUpdatedCrediteurRow(string category)
    {
        return Page.GetByRole(AriaRole.Row).Filter(new()
        {
            Has = Page.GetByRole(AriaRole.Gridcell, new() { Name = category, Exact = true })
        }).First;
    }

    /// <summary>Filters the Offertes grid on the number of the new quotation and returns its row.</summary>
    private async Task<ILocator> FindNewQuotationRowAsync()
    {
        Assert.That(_quotation.Nummer, Is.Not.Null, "The quotation number was not read after the first save.");
        string nummer = _quotation.Nummer!.Value.ToString(CultureInfo.InvariantCulture);

        ILocator filter = Page.GetByLabel("Filter Nummer", new() { Exact = true });
        await GridActions.FilterAsync(filter, nummer);

        ILocator row = Page.GetByRole(AriaRole.Row)
            .Filter(new() { Has = Page.GetByRole(AriaRole.Gridcell, new() { Name = nummer, Exact = true }) })
            .Filter(new() { Has = Page.GetByRole(AriaRole.Gridcell, new() { Name = _quotation.Kenteken, Exact = true }) });
        await row.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        return row;
    }

    private async Task<ILocator> FindNewMobilityTransactionRowAsync()
    {
        Assert.That(_mobilityTransaction.Kenteken, Is.Not.Null, "The vehicle registration has not been recorded.");
        Assert.That(_mobilityTransaction.Nummer, Is.Not.EqualTo(0), "The transaction number was not read after the first save.");
        string nummer = _mobilityTransaction.Nummer.ToString(CultureInfo.InvariantCulture);

        ILocator filter = Page.GetByLabel("Filter Nummer", new() { Exact = true });
        await GridActions.FilterAsync(filter, nummer);

        ILocator row = Page.GetByRole(AriaRole.Row)
            .Filter(new() { Has = Page.GetByRole(AriaRole.Gridcell, new() { Name = nummer, Exact = true }) });

        await row.WaitForAsync(new() { State = WaitForSelectorState.Visible });
        return row;
    }

}
