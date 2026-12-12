using ERA.D365.Tests.Playwright.Helpers;
using ERA.D365.Tests.Playwright.Pages;

namespace ERA.D365.Tests.Playwright.Tests;

/// <summary>
/// Checks local validation rules and cleanup behavior without a live tenant.
/// </summary>
[TestFixture, Category("Unit")]
public class OfflineTests
{
    /// <summary>
    /// Checks reverse cleanup order, error collection and removal of completed jobs.
    /// </summary>
    [Test]
    public async Task CleanupContinuesAfterError()
    {
        var cleanup = new TestDataCleanup();
        var calls = new List<int>();
        cleanup.Register("first", () => { calls.Add(1); return Task.CompletedTask; });
        cleanup.Register("second", () => { calls.Add(2); throw new Exception("failure"); });
        var errors = await cleanup.RunAsync();
        Assert.That(errors, Has.Count.EqualTo(1));
        Assert.That(calls, Is.EqualTo(new[] { 2, 1 }));
        Assert.That(await cleanup.RunAsync(), Is.Empty);
    }

    /// <summary>
    /// Ensures an unmarked customer cannot enter the deletion workflow.
    /// </summary>
    [Test]
    public void RejectUnmarkedDeletion()
    {
        var actions = new CardActions(null!, null!);
        Assert.ThrowsAsync<InvalidOperationException>(() => actions.DeleteAsync("Name", "Adatum Corporation"));
    }

    /// <summary>
    /// Rejects an ambiguous target before allowing writes.
    /// </summary>
    [Test]
    public void RejectImplicitTarget()
    {
        Assert.That(BusinessTest.HasExplicitTarget("https://businesscentral.dynamics.com/?noSignUpCheck=1"), Is.False);
    }

    /// <summary>
    /// Checks that localized control names match complete labels.
    /// </summary>
    [Test]
    public void ExactMatch()
    {
        var match = Ui.Exactly("Sign out", "Se déconnecter");
        Assert.That(match.IsMatch("SIGN OUT"), Is.True);
        Assert.That(match.IsMatch("Se déconnecter"), Is.True);
        Assert.That(match.IsMatch("Sign out now"), Is.False);
    }
}

/// <summary>
/// Checks the browser viewport used for demonstration recordings.
/// </summary>
[TestFixture, Category("PortfolioCheck")]
public class PortfolioTests : BaseTest
{
    /// <summary>
    /// Checks the viewport dimensions used for portfolio captures.
    /// </summary>
    [Test]
    public async Task VerifyPortfolioViewport()
    {
        await Page.SetContentAsync("""
            <body style="background:#103048;color:white;padding:8%;font:42px sans-serif">
            <h1>Business Central QA</h1><p>Local recording check · 1920 × 1080</p></body>
            """);
        Assert.That(Page.ViewportSize?.Width, Is.EqualTo(1920));
        Assert.That(Page.ViewportSize?.Height, Is.EqualTo(1080));
        await CaptureAsync("portfolio");
    }
}
