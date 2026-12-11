using Microsoft.Playwright;
using Reqnroll;
using Reqnroll.BoDi;

namespace CW2.PlaywrightTests.Support;

[Binding]
public sealed class PlaywrightHooks
{
    private readonly IObjectContainer _objectContainer;
    private readonly ScenarioContext _scenarioContext;
    private IPlaywright? _playwright;
    private IBrowser? _browser;

    public PlaywrightHooks(IObjectContainer objectContainer, ScenarioContext scenarioContext)
    {
        _objectContainer = objectContainer;
        _scenarioContext = scenarioContext;
    }

    [BeforeTestRun]
    public static void ConfigureAssertions() =>
        Assertions.SetDefaultExpectTimeout(15_000);

    [BeforeScenario]
    public async Task StartBrowser()
    {
        _playwright = await Playwright.CreateAsync();
        _browser = await _playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = false
        });

        IPage page = await _browser.NewPageAsync();
        _objectContainer.RegisterInstanceAs(new ActivePage(page)
        {
            AllowEmptyFormRecovery = _scenarioContext.ScenarioInfo.Tags.Contains("reloadEmptyForm")
        });
    }

    [BeforeStep]
    public void LimitEmptyFormRecovery()
    {
        ActivePage activePage = _objectContainer.Resolve<ActivePage>();
        if (activePage.PendingEmptyFormNavigation is not { } pending)
            return;

        string step = _scenarioContext.StepContext.StepInfo.Text;
        if (step != $"the label {pending.List} is present" && step != "I click on button Toevoegen")
            activePage.PendingEmptyFormNavigation = null;
    }

    [AfterScenario]
    public async Task StopBrowser()
    {
        try
        {
            if (_browser is not null)
                await _browser.CloseAsync();
        }
        finally
        {
            _playwright?.Dispose();
        }
    }
}
