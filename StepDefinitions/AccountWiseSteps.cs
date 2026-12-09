using CW2.PlaywrightTests.Support;
using Microsoft.Playwright;
using Reqnroll;

namespace CW2.PlaywrightTests.StepDefinitions;

[Binding]
public sealed class AccountWiseSteps : StepDefinitionsBase
{
    public AccountWiseSteps(ActivePage page) : base(page)
    {
    }

    [Given(@"^I have navigated to (.*) in the main menu of AccountWise$")]
    public async Task NavigateToAccountWiseMenu(string module)
    {
        ILocator accountWise = Page.GetByRole(AriaRole.Link, new() { Name = "AccountWise" });
        string href = await accountWise.GetAttributeAsync("href")
            ?? throw new InvalidOperationException("The AccountWise module link has no href.");
        await Page.GotoAsync(new Uri(new Uri(Page.Url), href).ToString());
        await Page.WaitForLoadStateAsync(LoadState.NetworkIdle);

        ILocator algemeen = Page.GetByRole(AriaRole.Treeitem, new() { Name = "Algemeen", Exact = true, Level = 1 });
        await Assertions.Expect(algemeen).ToBeVisibleAsync();
        if (await algemeen.GetAttributeAsync("aria-expanded") == "true")
            await algemeen.Locator("xpath=../button").ClickAsync();
        await Assertions.Expect(algemeen).ToHaveAttributeAsync("aria-expanded", "false");

        ILocator menuItem = Page.GetByRole(AriaRole.Navigation, new() { Name = "AccountWise" })
            .GetByRole(AriaRole.Treeitem, new() { Name = module, Exact = true, Level = 1 });
        await Assertions.Expect(menuItem).ToBeVisibleAsync();
        if (await menuItem.GetAttributeAsync("aria-expanded") == "false")
            await menuItem.Locator("xpath=../button").ClickAsync();
        await Assertions.Expect(menuItem).ToHaveAttributeAsync("aria-expanded", "true");
    }
}
