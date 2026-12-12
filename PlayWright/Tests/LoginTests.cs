using ERA.D365.Tests.Playwright.Helpers;
using ERA.D365.Tests.Playwright.Pages;

namespace ERA.D365.Tests.Playwright.Tests;

/// <summary>
/// Exercises interactive sign-in and sign-out with a fresh session.
/// </summary>
[TestFixture, Category("Authentication")]
public class LoginTests : BaseTest
{
    protected override bool RequireInteractiveLogin => true;

    /// <summary>
    /// Verifies that interactive sign-in exposes the account and search controls.
    /// </summary>
    [Test]
    public async Task TC001_Login()
    {
        await NavigateAndLoginAsync();
        await Expect(Ui.AccountButton(Page)).ToBeVisibleAsync();
        await Expect(Ui.SearchButton(Page)).ToBeVisibleAsync();
        await CaptureAsync("login_success");
    }

    /// <summary>
    /// Signs out and waits for evidence that the Microsoft session has ended.
    /// </summary>
    [Test]
    public async Task TC002_Logout()
    {
        await NavigateAndLoginAsync();
        await CaptureAsync("before_account_menu");
        var signOut = await Ui.OpenAccountMenuAsync(Page);
        await CaptureAsync("account_menu");
        await signOut.ClickAsync();
        await Ui.WaitForSignedOutAsync(Page, username: TestEnvironment.Required("D365_USERNAME"));
        await Expect(Ui.AccountButton(Page)).ToBeHiddenAsync();
        await CaptureAsync("logout_success");
    }
}
