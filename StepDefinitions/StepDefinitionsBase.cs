using CW2.PlaywrightTests.Support;
using Microsoft.Playwright;

namespace CW2.PlaywrightTests.StepDefinitions;

/// <summary>
/// Base class for all step definition classes. Steps must use <see cref="Page"/> instead of keeping their own
/// <see cref="IPage"/>, because opening a module switches the scenario to a new browser tab.
/// </summary>
public abstract class StepDefinitionsBase
{
    protected StepDefinitionsBase(ActivePage activePage)
    {
        ActivePage = activePage;
    }

    protected ActivePage ActivePage { get; }

    protected IPage Page => ActivePage.Page;
}
