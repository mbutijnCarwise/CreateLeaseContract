using Microsoft.Playwright;

namespace CW2.PlaywrightTests.Support;

public sealed class ActivePage
{
    public ActivePage(IPage page) => Page = page;

    public IPage Page { get; set; }
}