using Microsoft.Playwright;
using NUnit.Framework;

namespace CW2.PlaywrightTests.PageActions;

internal static class NavigationActions
{
    public static async Task NavigateWithErrorReloadAsync(IPage page, Func<Task> navigate, ILocator ready)
    {
        ILocator error = page.GetByText("Er is een onverwachte fout opgetreden.", new() { Exact = false })
            .Filter(new() { Visible = true }).First;

        for (int attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                if (!await error.IsVisibleAsync())
                    await navigate();

                await ready.Filter(new() { Visible = true }).Or(error).First
                    .WaitForAsync(new() { State = WaitForSelectorState.Visible });
                if (!await error.IsVisibleAsync())
                    return;
            }
            catch (Exception ex) when (ex is PlaywrightException or TimeoutException)
            {
                if (!await error.IsVisibleAsync())
                    throw;
            }

            if (attempt == 1)
                throw new InvalidOperationException("The application error returned after reloading during navigation.");

            TestContext.Out.WriteLine("Application error during navigation; clicking Herladen and retrying once.");
            var navigated = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void OnFrameNavigated(object? sender, IFrame frame)
            {
                if (frame == page.MainFrame)
                    navigated.TrySetResult();
            }

            page.FrameNavigated += OnFrameNavigated;
            try
            {
                await page.GetByRole(AriaRole.Link, new() { Name = "Herladen", Exact = true })
                    .Filter(new() { Visible = true }).ClickAsync();
                try
                {
                    await navigated.Task.WaitAsync(TimeSpan.FromSeconds(30));
                }
                catch (TimeoutException ex)
                {
                    throw new TimeoutException("Herladen did not navigate the page within 30 seconds.", ex);
                }
                await using IJSHandle loaded = await page.WaitForFunctionAsync("() => document.readyState !== 'loading'");
            }
            finally
            {
                page.FrameNavigated -= OnFrameNavigated;
            }
        }
    }

    public static async Task OpenGroupAsync(IPage page, string groupName)
    {
        ILocator navigation = page.GetByRole(AriaRole.Navigation)
            .Filter(new() { Has = page.GetByRole(AriaRole.Treeitem, new() { Name = groupName, Exact = true }) });
        if (groupName != "Algemeen")
        {
            await SetGroupExpandedAsync(
                navigation.GetByRole(AriaRole.Treeitem, new() { Name = "Algemeen", Exact = true }), false);
        }

        await SetGroupExpandedAsync(
            navigation.GetByRole(AriaRole.Treeitem, new() { Name = groupName, Exact = true }), true);

        ILocator startPage = navigation.GetByRole(AriaRole.Group, new() { Name = groupName, Exact = true })
            .GetByRole(AriaRole.Treeitem, new() { Name = "Startpagina", Exact = true });
        await startPage.ClickAsync();
        await Assertions.Expect(startPage).ToHaveAttributeAsync("aria-selected", "true");
    }

    private static async Task SetGroupExpandedAsync(ILocator group, bool expanded)
    {
        await Assertions.Expect(group).ToBeVisibleAsync();
        string expected = expanded ? "true" : "false";
        const int maxAttempts = 5;
        for (int attempt = 1; ; attempt++)
        {
            if (await group.GetAttributeAsync("aria-expanded") != expected)
            {
                // The tree's toggle button is a sibling of the treeitem and is hidden from the accessibility tree.
                await group.Locator("xpath=..")
                    .GetByRole(AriaRole.Button, new() { IncludeHidden = true }).ClickAsync();
            }
            try
            {
                await Assertions.Expect(group).ToHaveAttributeAsync("aria-expanded", expected, new() { Timeout = 3000 });
                return;
            }
            catch (PlaywrightException) when (attempt < maxAttempts)
            {
                TestContext.Out.WriteLine($"Navigation group did not reach aria-expanded={expected} (attempt {attempt}); retrying.");
            }
        }
    }

    public static async Task OpenInNavigation(IPage page, string item)
    {
        string[] path = item.Split(" -> ");
        ILocator navigation = page.GetByRole(AriaRole.Navigation)
            .Filter(new() { Has = page.GetByRole(AriaRole.Treeitem, new() { Name = path[0], Exact = true }) });
        ILocator scope = navigation;
        for (int index = 0; index < path.Length; index++)
        {
            ILocator navigationItem = scope.GetByRole(AriaRole.Treeitem, new() { Name = path[index], Exact = true })
                .Filter(new() { Visible = true });
            await Assertions.Expect(navigationItem).ToBeVisibleAsync();
            if (await navigationItem.GetAttributeAsync("aria-expanded") is not null)
            {
                await SetGroupExpandedAsync(navigationItem, true);
                scope = scope.GetByRole(AriaRole.Group, new() { Name = path[index], Exact = true });
            }
            else
            {
                Assert.That(index, Is.EqualTo(path.Length - 1), $"Navigation item '{path[index]}' is not an expandable group.");
                await navigationItem.ClickAsync();
            }
        }
    }

    public static Task CloseInNavigation(IPage page, string groupName) =>
        SetGroupExpandedAsync(
            page.GetByRole(AriaRole.Navigation)
                .GetByRole(AriaRole.Treeitem, new() { Name = groupName, Exact = true }), false);
}