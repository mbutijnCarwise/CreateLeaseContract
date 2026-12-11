using Microsoft.Playwright;

namespace CW2.PlaywrightTests.Support;

public sealed class ActivePage
{
    public ActivePage(IPage page) => Page = page;

    public IPage Page { get; set; }

    public bool AllowEmptyFormRecovery { get; set; }

    public (string List, Func<Task> Reopen)? PendingEmptyFormNavigation { get; set; }
}