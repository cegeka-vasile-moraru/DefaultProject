using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Csiusa.EndToEnd.Tests;

// What the Angular app does today, through a real browser: it starts by loading its runtime config
// from the BFF, then routes, and a page shows what the API answers.
[Collection(WebStackCollection.Name)]
public sealed class AppShellTests(WebStack stack)
{
    [Fact]
    public async Task The_app_starts_with_its_runtime_config_from_the_BFF_and_tells_a_new_visitor_how_to_book()
    {
        await using var context = await NewContextAsync();
        var page = await context.NewPageAsync();
        var consoleErrors = CollectConsoleErrors(page);

        var config = await page.RunAndWaitForResponseAsync(() => page.GotoAsync("/"), "**/api/config");

        Assert.Equal(200, config.Status);
        Assert.NotNull(await config.Request.HeaderValueAsync("X-Correlation-Id"));
        var body = await config.JsonAsync();
        Assert.Equal("/api", body!.Value.GetProperty("apiBasePath").GetString());

        await Expect(page).ToHaveTitleAsync("Booking");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Book an appointment" })).ToBeVisibleAsync();
        Assert.Empty(consoleErrors);
    }

    // The database of a test run starts empty, and adding an organization needs a signed-in user.
    [Fact]
    public async Task An_organization_the_API_does_not_have_is_said_not_to_exist()
    {
        await using var context = await NewContextAsync();
        var page = await context.NewPageAsync();

        await page.GotoAsync($"/organizations/{Guid.NewGuid()}");

        await Expect(page.GetByRole(AriaRole.Alert)).ToHaveTextAsync("This does not exist, or not any more.");
    }

    [Fact]
    public async Task An_unknown_address_shows_the_not_found_page_with_a_way_home()
    {
        await using var context = await NewContextAsync();
        var page = await context.NewPageAsync();
        var consoleErrors = CollectConsoleErrors(page);

        await page.GotoAsync("/no-such-page");

        await Expect(page).ToHaveTitleAsync("Page not found | Booking");
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Page not found" })).ToBeVisibleAsync();

        await page.GetByRole(AriaRole.Link, new() { Name = "Go to Home" }).ClickAsync();

        await Expect(page).ToHaveURLAsync(new Uri(stack.WebUrl, "/").ToString());
        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Book an appointment" })).ToBeVisibleAsync();
        Assert.Empty(consoleErrors);
    }

    private Task<IBrowserContext> NewContextAsync() =>
        stack.Browser.NewContextAsync(new BrowserNewContextOptions { BaseURL = stack.WebUrl.ToString() });

    private static List<string> CollectConsoleErrors(IPage page)
    {
        var errors = new List<string>();
        page.Console += (_, message) =>
        {
            if (message.Type == "error")
            {
                errors.Add(message.Text);
            }
        };
        page.PageError += (_, error) => errors.Add(error);
        return errors;
    }
}
