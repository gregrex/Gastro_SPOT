using Microsoft.Playwright;
using NUnit.Framework;

namespace GastroSpot.Tests.E2E.Tests;

[TestFixture]
[NonParallelizable]
public class ResponsiveAccessibilityTests : GastroSpotTestBase
{
    [Test]
    [Category("Responsive")]
    public async Task Login_OnSmallViewport_ShouldKeepContentWithinViewport()
    {
        await Page.SetViewportSizeAsync(375, 812);
        await Page.GotoAsync($"{BaseUrl}/login");
        await Page.WaitForLoadStateAsync(LoadState.DOMContentLoaded);

        await Expect(Page.Locator("main")).ToBeVisibleAsync();
        var dimensions = await Page.EvaluateAsync<ViewportDimensions>("""
            () => ({
                viewport: window.innerWidth,
                content: document.documentElement.scrollWidth
            })
            """);

        dimensions.Content.Should().BeLessOrEqualTo(dimensions.Viewport + 1,
            "login should not introduce horizontal scrolling on a 375px viewport");
        await Expect(Page.Locator("input[autocomplete='email']")).ToBeVisibleAsync();
        await Expect(Page.Locator("button[type='submit']")).ToBeVisibleAsync();
    }

    [Test]
    [Category("Accessibility")]
    public async Task AuthenticatedShell_ShouldExposeLandmarksAndKeyboardFocus()
    {
        await Page.SetViewportSizeAsync(375, 812);
        await LoginAsAdminAsync();
        await NavigateToAsync("/");

        await Expect(Page.Locator("main")).ToBeVisibleAsync();
        await Expect(Page.Locator("header").First).ToBeAttachedAsync();
        await Expect(Page.Locator("footer")).ToBeVisibleAsync();

        await Page.Keyboard.PressAsync("Tab");
        var activeTag = await Page.EvaluateAsync<string>("() => document.activeElement?.tagName ?? ''");
        activeTag.Should().NotBe("BODY", "keyboard navigation should move focus to an interactive element");

        var dimensions = await Page.EvaluateAsync<ViewportDimensions>("""
            () => ({
                viewport: window.innerWidth,
                content: document.documentElement.scrollWidth
            })
            """);
        dimensions.Content.Should().BeLessOrEqualTo(dimensions.Viewport + 1,
            "authenticated shell should not overflow horizontally on mobile");
    }

    private sealed class ViewportDimensions
    {
        public int Viewport { get; set; }
        public int Content { get; set; }
    }
}
