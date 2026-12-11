using CW2.PlaywrightTests.PageActions;
using CW2.PlaywrightTests.Support;
using Microsoft.Playwright;
using NUnit.Framework;
using Reqnroll;

namespace CW2.PlaywrightTests.StepDefinitions;

/// <summary>
/// Steps that are not specific to one module. Reqnroll bindings are global, so every step here can be used in any feature.
/// </summary>
[Binding]
public sealed class CommonSteps : StepDefinitionsBase
{
    private static readonly string BaseUrl = "https://localhost:7095/login?returnUrl=%2F";

    public CommonSteps(ActivePage page) : base(page)
    {
    }

    [Given(@"^CW2 is started and logged in as user (.*) in administration (.*)$")]
    public async Task NavigateToWebsite(string user, string administration)
    {
        IResponse? _response = await Page.GotoAsync(BaseUrl);
        Assert.That(_response?.Ok, Is.True);

        await Page.GetByLabel("Gebruikerscode").FillAsync(user);
        await Page.GetByLabel("Wachtwoord").FillAsync(user);

        await Page.GetByRole(AriaRole.Button, new() { Name = "Inloggen" }).ClickAsync();
    }

    [When(@"^I navigate to (.*) in the modules$")]
    public async Task NavigateInModules(string moduleName)
    {
        string? navigationGroup = null;
        if (moduleName.EndsWith(" Activiteiten", StringComparison.Ordinal))
        {
            navigationGroup = "Activiteiten";
            moduleName = moduleName[..^" Activiteiten".Length];
        }
        else if (moduleName.EndsWith(" Algemeen", StringComparison.Ordinal))
        {
            navigationGroup = "Algemeen";
            moduleName = moduleName[..^" Algemeen".Length];
        }

        ActivePage.Page = await Page.RunAndWaitForPopupAsync(() => Page.GetByRole(AriaRole.Link, new() { Name = moduleName }).ClickAsync());
        if (moduleName == "RentWise")
            await TariffDialogs.RegisterHandlerAsync(Page);
        if (navigationGroup is not null)
            await NavigationActions.OpenGroupAsync(Page, navigationGroup);
    }

    [When(@"^I close (.*)$")]
    public Task CloseWindow(string groupName) =>
        NavigationActions.CloseInNavigation(Page, groupName);

    [When(@"^I open (.*) in the main menu$")]
    public Task OpenInNavigation(string item) =>
        NavigationActions.OpenInNavigation(Page, item);

    [Then(@"^the label (.*) is present$")]
    public async Task TheLabelIsPresent(string label)
    {
        ILocator title = Page.GetByRole(AriaRole.Heading, new() { Name = label, Exact = true });
        await title.WaitForAsync(new() { State = WaitForSelectorState.Visible });

        string actualTitle = (await title.InnerTextAsync()).Trim();
        StringAssert.Contains(label, actualTitle);
    }

    [When(@"^I wait for (.*) seconds$")]
    public async Task WaitForSeconds(int seconds)
    {
        await Task.Delay(seconds * 1000);
    }

    [When(@"^I click on button (.*)$")]
    public async Task ClickOnButton(string buttonName)
    {
        if (buttonName == "Toevoegen" && ActivePage.PendingEmptyFormNavigation is { } pending)
        {
            ActivePage.PendingEmptyFormNavigation = null;
            ILocator ready = Page.GetByLabel("Reservering op categorie", new() { Exact = true })
                .Filter(new() { Visible = true }).First;
            await NavigationActions.NavigateWithErrorReloadAsync(Page, async () =>
            {
                if (await ready.IsVisibleAsync())
                    return;

                ILocator heading = Page.GetByRole(AriaRole.Heading, new() { Name = pending.List, Exact = true })
                    .Filter(new() { Visible = true }).First;
                if (!await heading.IsVisibleAsync())
                    await pending.Reopen();

                await Page.GetByRole(AriaRole.Button, new() { Name = buttonName, Exact = true })
                    .Filter(new() { Visible = true }).First.ClickAsync();
            }, ready);
            return;
        }

        // Use the visible button: hidden copies (e.g. on tabs that are open in the background) can come first.
        await Page.GetByRole(AriaRole.Button, new() { Name = buttonName, Exact = true })
            .Filter(new() { Visible = true }).First.ClickAsync();
    }

    [When(@"^I click on link (.*)$")]
    public async Task ClickOnLink(string linkName)
    {
        // Use the visible link: hidden copies (e.g. on tabs that are open in the background) can come first.
        await Page.GetByRole(AriaRole.Link, new() { Name = linkName, Exact = true })
            .Filter(new() { Visible = true }).First.ClickAsync();
    }

    [When(@"^I click on the second button (.*)$")]
    public async Task ClickOnTheSecondButton(string buttonName)
    {
        ILocator button = Page.GetByRole(AriaRole.Button, new() { Name = buttonName }).Nth(1);
        await button.ClickAsync();
    }

    [When(@"^I click on tab (.*)$")]
    public async Task ClickOnTab(string tabName)
    {
        await Page.GetByRole(AriaRole.Tab, new() { Name = tabName }).First.ClickAsync();
    }

    [When(@"^I click on dropdown (.*)$")]
    public async Task ClickOnDropdown(string dropdownName)
    {
        await Page.GetByLabel(dropdownName, new() { Exact = true }).ClickAsync();
    }

    [When(@"^I fill in the (.*) field with (.*)$")]
    public async Task FillInField(string field, string value)
    {
        // Some labels (e.g. Huurder) exist on several tabs; only the one on the opened tab is visible.
        ILocator input = Page.GetByLabel(field, new() { Exact = true }).Filter(new() { Visible = true }).First;
        await TariffDialogs.FillAndLeaveAsync(input, value, true);
    }

    [Then(@"^the window heading (.*) is shown$")]
    public async Task TheWindowIsShown(string windowName)
    {
        // Web-first assertion: retries until the (new) page heading contains the text,
        // avoiding races where the previous page's heading is still visible.
        ILocator heading = Page.Locator("h1:visible").First;
        await Assertions.Expect(heading).ToContainTextAsync(windowName.Trim());
    }

    /// <summary>
    /// Checks the items of a menu: the tabs of a module page (e.g. Verhuuractiviteiten in RentWise)
    /// or an expanded group of the main menu tree (e.g. Debiteuren in AccountWise).
    /// The table needs a header row, e.g. "| Menu item |".
    /// </summary>
    [Then(@"^the (.*) menu contains:$")]
    public async Task TheMenuContains(string menuName, Table table)
    {
        ILocator menu = Page.GetByRole(AriaRole.Navigation, new() { Name = menuName, Exact = true })
            .Or(Page.GetByRole(AriaRole.Group, new() { Name = menuName, Exact = true }))
            .Or(Page.GetByRole(AriaRole.Tabpanel, new() { Name = menuName, Exact = true }))
            .Filter(new() { Visible = true }).First;
        await Assertions.Expect(menu).ToBeVisibleAsync();

        foreach (var row in table.Rows)
        {
            string item = row[0];
            ILocator menuItem = menu.GetByRole(AriaRole.Treeitem, new() { Name = item, Exact = true })
                .Or(menu.GetByRole(AriaRole.Button, new() { Name = item, Exact = true }))
                .Or(menu.GetByRole(AriaRole.Tab, new() { Name = item, Exact = true }));
            await Assertions.Expect(menuItem.First).ToBeVisibleAsync();
        }
    }
}
