using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace Csiusa.EndToEnd.Tests;

// What an anonymous visitor gets. Signing in needs a real Auth0 tenant, so Bff.Tests cover it against a fake one.
[Collection(WebStackCollection.Name)]
public sealed class SignInTests(WebStack stack)
{
    [Fact]
    public async Task A_visitor_is_offered_to_sign_in_and_come_back_to_the_same_page()
    {
        await using var context = await stack.Browser.NewContextAsync(new() { BaseURL = stack.WebUrl.ToString() });
        var page = await context.NewPageAsync();

        await page.GotoAsync("/admin/errors");

        await Expect(page.GetByRole(AriaRole.Link, new() { Name = "Sign in" }))
            .ToHaveAttributeAsync("href", "/api/auth/login?returnUrl=%2Fadmin%2Ferrors");
    }

    [Theory]
    [InlineData("/bookings")]
    [InlineData("/manage")]
    public async Task A_page_for_signed_in_users_asks_a_visitor_to_sign_in(string path)
    {
        await using var context = await stack.Browser.NewContextAsync(new() { BaseURL = stack.WebUrl.ToString() });
        var page = await context.NewPageAsync();

        await page.GotoAsync(path);

        await Expect(page.GetByRole(AriaRole.Heading, new() { Name = "Sign in to continue" })).ToBeVisibleAsync();
        await Expect(page.GetByRole(AriaRole.Main).GetByRole(AriaRole.Link, new() { Name = "Sign in" }))
            .ToHaveAttributeAsync("href", $"/api/auth/login?returnUrl={Uri.EscapeDataString(path)}");
    }

    [Fact]
    public async Task The_API_refuses_a_visitor_through_the_BFF()
    {
        await using var context = await stack.Browser.NewContextAsync(new() { BaseURL = stack.WebUrl.ToString() });

        var response = await context.APIRequest.GetAsync("/api/bookings",
            new() { Headers = [new("X-CSRF", "1")] });

        Assert.Equal(401, response.Status);
    }
}
