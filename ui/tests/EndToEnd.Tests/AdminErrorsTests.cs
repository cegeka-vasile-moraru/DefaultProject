using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Csiusa.EndToEnd.Tests;

// The admin page through the real browser, BFF, API and Postgres: every error it lists comes back as it says.
[Collection(WebStackCollection.Name)]
public sealed class AdminErrorsTests(WebStack stack)
{
    [Fact]
    public async Task Every_listed_call_gets_the_answer_the_page_expects()
    {
        await using var context = await NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("/");
        await page.GetByRole(AriaRole.Link, new() { Name = "Admin" }).ClickAsync();
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Health and errors" })).ToBeVisibleAsync();

        var rows = await page.Locator("app-simulated-call-row").AllAsync();
        Assert.NotEmpty(rows);
        foreach (var row in rows)
        {
            await row.GetByRole(AriaRole.Button).ClickAsync();
            await Expect(row.GetByText(", as expected")).ToBeVisibleAsync(new() { Timeout = 15_000 });
        }
    }

    [Theory]
    [InlineData("Exception in a click", "Simulated exception in a click.")]
    [InlineData("Unhandled promise", "Simulated unhandled promise.")]
    [InlineData("Page that fails to load", "Simulated page that fails to load.")]
    public async Task A_browser_error_reaches_the_console(string trigger, string message)
    {
        await using var context = await NewContextAsync();
        var page = await context.NewPageAsync();
        await page.GotoAsync("/admin/errors");

        var logged = await page.RunAndWaitForConsoleMessageAsync(
            () => page.GetByText(trigger, new() { Exact = true }).ClickAsync(),
            new() { Predicate = entry => entry.Text.Contains(message, StringComparison.Ordinal) });

        Assert.Equal("error", logged.Type);
    }

    private Task<IBrowserContext> NewContextAsync() =>
        stack.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = stack.WebUrl.ToString() });
}
