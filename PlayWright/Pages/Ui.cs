using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace ERA.D365.Tests.Playwright.Pages;

/// <summary>
/// Shared locator helpers for English and French UI.
/// </summary>
public static class Ui
{
    public static Regex Exactly(params string[] names) =>
        new(
            $"^({string.Join("|", names.Select(n =>
                Regex.Escape(n).Replace("\\ ", " ")))})$",
            RegexOptions.IgnoreCase);

    public static ILocator Button(IPage page, params string[] names) =>
        page.GetByRole(
            AriaRole.Button,
            new() { NameRegex = Exactly(names) });

    public static ILocator SearchButton(IPage page) =>
        Button(page, "Search", "Rechercher");

    public static ILocator AccountButton(IPage page) =>
        page.GetByRole(
            AriaRole.Button,
            new()
            {
                NameRegex = new Regex(
                    "Account manager|Responsable de compte",
                    RegexOptions.IgnoreCase)
            });

    /// <summary>
    /// Returns the Microsoft account sign-out button.
    /// </summary>
    public static ILocator SignOutButton(IPage page) =>
        page.Locator("#mectrl_body_signOut");

    /// <summary>
    /// Opens the account menu and waits for the sign-out button.
    /// </summary>
    public static async Task<ILocator> OpenAccountMenuAsync(
        IPage page)
    {
        var accountButton = AccountButton(page);
        var signOutButton = SignOutButton(page);

        await accountButton.WaitForAsync(new()
        {
            State = WaitForSelectorState.Visible,
            Timeout = 60_000
        });

        if (await signOutButton.IsVisibleAsync())
            return signOutButton;

        await accountButton.ClickAsync();

        try
        {
            await signOutButton.WaitForAsync(new()
            {
                State = WaitForSelectorState.Visible,
                Timeout = 10_000
            });
        }
        catch (TimeoutException)
        {
            // Retry once if the account menu did not open.
            if (!await signOutButton.IsVisibleAsync())
            {
                await page.Keyboard.PressAsync("Escape");

                await accountButton.ClickAsync();

                await signOutButton.WaitForAsync(new()
                {
                    State = WaitForSelectorState.Visible,
                    Timeout = 20_000
                });
            }
        }

        return signOutButton;
    }

    /// <summary>
    /// Targets the iframe that hosts Business Central records and lists.
    /// </summary>
    public static IFrameLocator App(IPage page) =>
        page.FrameLocator("iframe[src*='runinframe=1']");

    /// <summary>
    /// Closes a teaching dialog when it obscures the active card.
    /// </summary>
    public static async Task DismissHelpAsync(IPage page)
    {
        var dismiss = App(page).GetByRole(AriaRole.Dialog,
            new() { NameRegex = new Regex("^(About |À propos)", RegexOptions.IgnoreCase) })
            .GetByRole(AriaRole.Button, new() { NameRegex = Exactly("Dismiss", "Skip", "Ignorer") });
        try { await dismiss.WaitForAsync(new() { Timeout = 1200 }); }
        catch (TimeoutException) { return; }
        await dismiss.ClickAsync();
    }

    private static bool IsMicrosoftLogin(string address)
    {
        var uri = new Uri(address);
        return uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort &&
            uri.Host is "login.microsoftonline.com" or "login.windows.net";
    }

    /// <summary>
    /// Handles account selection and verifies a sign-out message or a new login prompt.
    /// </summary>
    public static async Task WaitForSignedOutAsync(IPage page, int timeoutMs = 60_000, string? username = null)
    {
        var confirmation = page.GetByText(new Regex(
            @"(you signed out of your account|you('ve|’ve| have| are|'re|’re) (been )?signed out|successfully signed out|vous (êtes|avez été) déconnecté|déconnexion réussie)",
            RegexOptions.IgnoreCase));
        var login = page.Locator("#i0116:visible");
        var finished = login.Or(confirmation).First;
        if (!string.IsNullOrWhiteSpace(username))
        {
            var chooser = page.GetByText(new Regex(
                "Pick an account to sign out|Choose an account to sign out|Sélectionnez un compte à déconnecter|Choisir un compte à déconnecter",
                RegexOptions.IgnoreCase));
            await finished.Or(chooser).First.WaitForAsync(new() { Timeout = timeoutMs });
            if (await chooser.IsVisibleAsync() && IsMicrosoftLogin(page.Url))
                await page.GetByText(username, new() { Exact = true }).ClickAsync();
        }
        await finished.WaitForAsync(new() { Timeout = timeoutMs });
        var url = new Uri(page.Url);
        if (url.Scheme != Uri.UriSchemeHttps ||
            url.Host is not ("login.microsoftonline.com" or "login.windows.net" or "businesscentral.dynamics.com") || !url.IsDefaultPort)
            throw new InvalidOperationException("Unexpected sign-out destination.");
    }
}
