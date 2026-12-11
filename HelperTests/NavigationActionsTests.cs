using CW2.PlaywrightTests.PageActions;
using CW2.PlaywrightTests.StepDefinitions;
using CW2.PlaywrightTests.Support;
using Microsoft.Playwright;
using Microsoft.Playwright.NUnit;
using NUnit.Framework;

namespace CW2.PlaywrightTests.HelperTests;

public class NavigationActionsTests : PageTest
{
    [TestCase("Overeenkomsten", "none", 1)]
    [TestCase("Overeenkomsten", "before", 2)]
    [TestCase("Overeenkomsten", "after", 2)]
    [TestCase("Reserveringen", "before", 2)]
    [TestCase("Reserveringen", "after", 2)]
    public async Task OpensEmptyFormAfterRecoveringFromApplicationError(string list, string failure, int expectedLoads)
    {
        int loads = 0;
        await Context.RouteAsync("https://navigation.test/module", route =>
        {
            loads++;
            bool firstLoad = loads == 1;
            string errorState = firstLoad && failure == "before" ? "" : "hidden";
            string listState = firstLoad ? "" : "hidden";
            string onAdd = firstLoad && failure == "after" ? "error" : "form";
            return route.FulfillAsync(new()
            {
                ContentType = "text/html",
                Body = $"""
                    <nav><span onclick="document.getElementById('tab').hidden = false">Verhuuractiviteiten</span></nav>
                    <button id="tab" role="tab" hidden onclick="document.getElementById('list').hidden = false">{list}</button>
                    <section id="list" {listState}>
                      <h1>{list}</h1>
                      <button onclick="document.getElementById('{onAdd}').hidden = false">Toevoegen</button>
                    </section>
                    <section id="form" hidden>
                      <label><input type="checkbox">Reservering op categorie</label>
                    </section>
                    <div id="error" {errorState}>Er is een onverwachte fout opgetreden. <a href="/module">Herladen</a></div>
                    """
            });
        });
        await Page.GotoAsync("https://navigation.test/module");
        var activePage = new ActivePage(Page);
        activePage.PendingEmptyFormNavigation = (list, async () =>
        {
            await Page.GetByText("Verhuuractiviteiten", new() { Exact = true }).ClickAsync();
            await Page.GetByRole(AriaRole.Tab, new() { Name = list, Exact = true }).ClickAsync();
        });
        var steps = new CommonSteps(activePage);

        await steps.ClickOnButton("Toevoegen");

        Assert.That(loads, Is.EqualTo(expectedLoads));
        Assert.That(activePage.PendingEmptyFormNavigation, Is.Null);
        await Expect(Page.GetByLabel("Reservering op categorie")).ToBeVisibleAsync();
    }

    [Test]
    public async Task DoesNotReloadAnUntaggedButtonClick()
    {
        await Page.SetContentAsync("""
            <button onclick="document.getElementById('result').textContent = 'clicked'">Toevoegen</button>
            <div id="result"></div>
            <div>Er is een onverwachte fout opgetreden. <a href="/">Herladen</a></div>
            """);

        await new CommonSteps(new ActivePage(Page)).ClickOnButton("Toevoegen");

        await Expect(Page.Locator("#result")).ToHaveTextAsync("clicked");
    }

    [TestCase(0, 1)]
    [TestCase(1, 2)]
    public async Task ReloadsApplicationErrorOnceDuringNavigation(int errors, int expectedLoads)
    {
        int loads = 0;
        await Context.RouteAsync("https://navigation.test/module", route =>
        {
            loads++;
            return route.FulfillAsync(new()
            {
                ContentType = "text/html",
                Body = $"""
                    <button onclick="document.getElementById('{(loads <= errors ? "error" : "ready")}').hidden = false">Open</button>
                    <div id="error" hidden>Er is een onverwachte fout opgetreden. <a href="/module">Herladen</a></div>
                    <div id="ready" hidden>Vehicles ready</div>
                    """
            });
        });
        await Page.GotoAsync("https://navigation.test/module");

        await NavigationActions.NavigateWithErrorReloadAsync(Page,
            () => Page.GetByRole(AriaRole.Button, new() { Name = "Open" }).ClickAsync(),
            Page.GetByText("Vehicles ready"));

        Assert.That(loads, Is.EqualTo(expectedLoads));
        await Expect(Page.GetByText("Vehicles ready")).ToBeVisibleAsync();
    }

    [Test]
    public async Task WaitsForDelayedReloadBeforeRetryingNavigation()
    {
        int loads = 0;
        await Context.RouteAsync("https://navigation.test/module", route =>
        {
            loads++;
            return route.FulfillAsync(new()
            {
                ContentType = "text/html",
                Body = loads == 1
                    ? """
                      <div>Er is een onverwachte fout opgetreden.
                        <a href="/module" onclick="event.preventDefault(); setTimeout(() => location.reload(), 300)">Herladen</a>
                      </div>
                      """
                    : """<button onclick="document.getElementById('ready').hidden = false">Open</button><div id="ready" hidden>Ready</div>"""
            });
        });
        await Page.GotoAsync("https://navigation.test/module");

        await NavigationActions.NavigateWithErrorReloadAsync(Page,
            () => Page.GetByRole(AriaRole.Button, new() { Name = "Open" }).ClickAsync(),
            Page.GetByText("Ready"));

        Assert.That(loads, Is.EqualTo(2));
        await Expect(Page.GetByText("Ready")).ToBeVisibleAsync();
    }

    [Test]
    public async Task StopsIfApplicationErrorReturnsAfterReload()
    {
        int loads = 0;
        await Context.RouteAsync("https://navigation.test/module", route =>
        {
            loads++;
            return route.FulfillAsync(new()
            {
                ContentType = "text/html",
                Body = """
                    <button onclick="document.getElementById('error').hidden = false">Open</button>
                    <div id="error" hidden>Er is een onverwachte fout opgetreden. <a href="/module">Herladen</a></div>
                    <div hidden>Vehicles ready</div>
                    """
            });
        });
        await Page.GotoAsync("https://navigation.test/module");

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await NavigationActions.NavigateWithErrorReloadAsync(Page,
                () => Page.GetByRole(AriaRole.Button, new() { Name = "Open" }).ClickAsync(),
                Page.GetByText("Vehicles ready")));

        Assert.That(exception!.Message, Does.Contain("returned after reloading"));
        Assert.That(loads, Is.EqualTo(2));
    }

    [Test]
    public async Task DoesNotReloadForUnrelatedNavigationFailures()
    {
        await Page.SetContentAsync("<div>Vehicles ready</div>");
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await NavigationActions.NavigateWithErrorReloadAsync(Page,
                () => throw new InvalidOperationException("Navigation failed"),
                Page.GetByText("Vehicles ready")));
        Assert.That(exception!.Message, Is.EqualTo("Navigation failed"));
    }

    private async Task PrepareModuleAsync(bool activitiesExpanded, bool ignoreFirstToggle)
    {
        await Context.RouteAsync("https://navigation.test/module", route => route.FulfillAsync(new()
        {
            ContentType = "text/html",
            Body = """
                <h1>LeaseWise &middot; Algemeen</h1>
                <nav aria-label="LeaseWise">
                  <div role="tree">
                    <div>
                      <button aria-hidden="true"
                        onclick="const item=this.nextElementSibling; const expanded=item.getAttribute('aria-expanded') !== 'true'; item.setAttribute('aria-expanded', expanded); document.querySelector('[role=group][aria-label=Algemeen]').hidden=!expanded">Toggle</button>
                      <div role="treeitem" aria-expanded="true">Algemeen</div>
                    </div>
                    <div role="group" aria-label="Algemeen">
                      <a role="treeitem" href="#" aria-selected="false"
                        onclick="this.setAttribute('aria-selected', 'true'); document.querySelector('h1').innerHTML='LeaseWise &middot; Algemeen'">Startpagina</a>
                    </div>
                    <div>
                      <button aria-hidden="true"
                        onclick="const item=this.nextElementSibling; const expanded=item.getAttribute('aria-expanded') !== 'true'; item.setAttribute('aria-expanded', expanded); document.querySelector('[role=group][aria-label=Activiteiten]').hidden=!expanded">Toggle</button>
                      <div role="treeitem" aria-expanded="false">Activiteiten</div>
                    </div>
                    <div role="group" aria-label="Activiteiten" hidden>
                      <a role="treeitem" href="#" aria-selected="false"
                        onclick="this.setAttribute('aria-selected', 'true'); document.querySelector('h1').innerHTML='LeaseWise &middot; Activiteiten'">Startpagina</a>
                      <a role="treeitem" href="#" onclick="document.querySelector('h1').textContent='Leaseoffertes'">Leaseoffertes</a>
                    </div>
                  </div>
                </nav>
                """
        }));
        await Page.SetContentAsync("""<a href="https://navigation.test/module" target="_blank">LeaseWise</a>""");
        if (ignoreFirstToggle)
        {
            await Context.AddInitScriptAsync("""
                document.addEventListener('click', event => {
                    event.stopImmediatePropagation();
                    event.preventDefault();
                }, { capture: true, once: true });
                """);
        }
        if (activitiesExpanded)
        {
            await Context.AddInitScriptAsync("""
                document.addEventListener('DOMContentLoaded', () => {
                    const item = [...document.querySelectorAll('[role=treeitem]')].find(el => el.textContent === 'Activiteiten');
                    item.setAttribute('aria-expanded', 'true');
                    document.querySelector('[role=group][aria-label=Activiteiten]').hidden = false;
                });
                """);
        }
    }

    [TestCase("LeaseWise Activiteiten", false, false)]
    [TestCase("LeaseWise Activiteiten", true, false)]
    [TestCase("LeaseWise Activiteiten", false, true)]
    [TestCase("LeaseWise Algemeen", false, false)]
    [TestCase("LeaseWise", false, false)]
    public async Task NavigateInModulesSelectsRequestedGroup(string moduleName, bool activitiesExpanded, bool ignoreFirstToggle)
    {
        await PrepareModuleAsync(activitiesExpanded, ignoreFirstToggle);
        var activePage = new ActivePage(Page);
        var steps = new CommonSteps(activePage);
        await steps.NavigateInModules(moduleName);

        IPage modulePage = activePage.Page;
        bool requestedActivities = moduleName.EndsWith(" Activiteiten", StringComparison.Ordinal);
        await Expect(modulePage.GetByRole(AriaRole.Treeitem, new() { Name = "Algemeen", Exact = true }))
            .ToHaveAttributeAsync("aria-expanded", requestedActivities ? "false" : "true");
        await Expect(modulePage.GetByRole(AriaRole.Treeitem, new() { Name = "Activiteiten", Exact = true }))
            .ToHaveAttributeAsync("aria-expanded", requestedActivities ? "true" : "false");
        await steps.TheWindowIsShown(requestedActivities ? "LeaseWise \u00b7 Activiteiten" : "LeaseWise \u00b7 Algemeen");
        if (moduleName != "LeaseWise")
        {
            await Expect(modulePage.GetByRole(AriaRole.Group, new() { Name = requestedActivities ? "Activiteiten" : "Algemeen", Exact = true })
                .GetByRole(AriaRole.Treeitem, new() { Name = "Startpagina", Exact = true }))
                .ToHaveAttributeAsync("aria-selected", "true");
        }
        if (requestedActivities)
        {
            await steps.OpenInNavigation("Leaseoffertes");
            await steps.TheLabelIsPresent("Leaseoffertes");
        }
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task CloseGroupAndOpenMenuPath(bool activitiesExpanded)
    {
        await PrepareModuleAsync(activitiesExpanded, false);
        var activePage = new ActivePage(Page);
        var steps = new CommonSteps(activePage);
        await steps.NavigateInModules("LeaseWise");

        ILocator algemeen = activePage.Page.GetByRole(AriaRole.Treeitem, new() { Name = "Algemeen", Exact = true });
        await steps.CloseWindow("Algemeen");
        await Expect(algemeen).ToHaveAttributeAsync("aria-expanded", "false");
        await steps.CloseWindow("Algemeen");
        await Expect(algemeen).ToHaveAttributeAsync("aria-expanded", "false");

        await steps.OpenInNavigation("Activiteiten -> Leaseoffertes");
        await Expect(activePage.Page.GetByRole(AriaRole.Treeitem, new() { Name = "Activiteiten", Exact = true }))
            .ToHaveAttributeAsync("aria-expanded", "true");
        await steps.TheLabelIsPresent("Leaseoffertes");
    }
}
