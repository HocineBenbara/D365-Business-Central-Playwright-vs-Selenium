using Microsoft.Playwright;

namespace ERA.D365.Tests.Playwright.Pages;

/// <summary>
/// Handles Microsoft sign-in and checks the origin before entering credentials.
/// </summary>
public sealed class AzureADLoginPage(IPage page)
{
    private ILocator UsernameInput => page.Locator("#i0116");
    private ILocator PasswordInput => page.Locator("#i0118");
    private ILocator PrimaryButton => page.Locator("#idSIButton9");

    public async Task<bool> IsShownAsync(int timeoutMs = 5_000)
    {
        try
        {
            await UsernameInput.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = timeoutMs });
            return true;
        }
        catch (TimeoutException)
        {
            return false;
        }
    }

    /// <summary>
    /// Rejects unexpected origins before sending credentials.
    /// </summary>
    private void RequireMicrosoftLogin()
    {
        var url = new Uri(page.Url);
        if (url.Scheme != Uri.UriSchemeHttps || !url.IsDefaultPort ||
            url.Host is not ("login.microsoftonline.com" or "login.windows.net"))
            throw new InvalidOperationException("Unexpected sign-in origin. No credentials entered on this page.");
    }

    /// <summary>
    /// Submits the Microsoft credentials and waits for the application to load.
    /// </summary>
    public async Task LoginAsync(string username, string password)
    {
        await UsernameInput.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 15_000 });
        RequireMicrosoftLogin();
        await UsernameInput.FillAsync(username);
        await PrimaryButton.ClickAsync();

        await PasswordInput.WaitForAsync(new() { State = WaitForSelectorState.Visible, Timeout = 30_000 });
        RequireMicrosoftLogin();
        await SubmitPasswordAsync(password);

        await WaitForApplicationAsync();
    }

    /// <summary>
    /// Handles a transient empty-password warning with at most one resubmission.
    /// </summary>
    internal async Task SubmitPasswordAsync(string password)
    {
        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException("D365_PASSWORD is empty.");
        for (var attempt = 0; attempt < 2; attempt++)
        {
            RequireMicrosoftLogin();
            await PasswordInput.FillAsync(password);
            await PasswordInput.BlurAsync();
            if (await PasswordInput.InputValueAsync() != password) continue;
            RequireMicrosoftLogin();
            await PrimaryButton.ClickAsync();
            // A retry is allowed only for Microsoft's empty-field validation.
            var empty = page.Locator("#passwordError:visible").Filter(new()
            {
                HasTextRegex = new System.Text.RegularExpressions.Regex(
                    @"Please enter your password|Veuillez (entrer|saisir) votre mot de passe",
                    System.Text.RegularExpressions.RegexOptions.IgnoreCase)
            });
            try { await empty.WaitForAsync(new() { Timeout = 1500 }); }
            catch (TimeoutException) { return; }
            if (!await PasswordInput.IsVisibleAsync() || (await PasswordInput.InputValueAsync()).Length != 0) return;
        }
        throw new InvalidOperationException("Microsoft password field remained empty. Check the login screen.");
    }

    /// <summary>
    /// Handles the optional stay-signed-in prompt and waits for Business Central.
    /// </summary>
    internal async Task WaitForApplicationAsync(int timeoutMs = 60000)
    {
        var ready = Ui.SearchButton(page);
        var prompt = page.GetByText(new System.Text.RegularExpressions.Regex(
            "Stay signed in|Rester connecté|Maintenir la connexion|Rester identifié|Voulez-vous rester connecté",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase)).Filter(new() { Visible = true });
        var decline = page.Locator("#idBtn_Back:visible");
        var error = page.Locator("#passwordError:visible, #usernameError:visible, #service_exception_message:visible");
        var timer = System.Diagnostics.Stopwatch.StartNew();
        var answered = false;
        while (timer.ElapsedMilliseconds < timeoutMs)
        {
            var uri = new Uri(page.Url);
            if (uri.Host == "businesscentral.dynamics.com" && uri.Scheme == "https" &&
                await ready.IsVisibleAsync()) return;
            if (uri.Host is "login.microsoftonline.com" or "login.windows.net")
            {
                if (await error.CountAsync() > 0)
                    throw new InvalidOperationException("Microsoft sign-in error. Review failure.png locally.");
                if (!answered && await prompt.CountAsync() > 0 && await decline.IsVisibleAsync())
                {
                    RequireMicrosoftLogin();
                    await decline.ClickAsync(new() { Timeout = 5000 });
                    answered = true;
                }
            }
            await Task.Delay(250);
        }
        var host = new Uri(page.Url).Host;
        var challenge = await page.Locator("#idDiv_SAOTCS_Proofs:visible, #idRichContext_DisplaySign:visible, #idTxtBx_SAOTCC_OTC:visible").CountAsync() > 0;
        throw new TimeoutException($"Sign-in incomplete. Host={host}, promptAnswered={answered}, verificationVisible={challenge}. Check failure.png.");
    }
}
