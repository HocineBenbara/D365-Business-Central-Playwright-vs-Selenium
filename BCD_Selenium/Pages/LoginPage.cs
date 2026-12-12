using static ERA.D365.Tests.Selenium.Helpers.TestEnvironment;
using System.Text.RegularExpressions;

namespace ERA.D365.Tests.Selenium.Pages;

/// <summary>
/// Handles Microsoft sign-in, Business Central readiness and account sign-out.
/// </summary>
public sealed class LoginPage(Ui ui)
{
    private const string Buttons = "button,[role=button]";
    public IWebElement? Search => ui.Find(Buttons, Ui.Exactly("Search", "Rechercher"));
    private IWebElement? Account => ui.Find(Buttons, new Regex("Account manager|Responsable de compte|Gestionnaire de compte"));
    /// <summary>
    /// Checks the HTTPS origin and rejects URLs with embedded user information.
    /// </summary>
    public static bool Trusted(string url) => Uri.TryCreate(url, UriKind.Absolute, out var u)
        && u.Scheme == "https" && u.IsDefaultPort && u.UserInfo == ""
        && u.Host is "login.microsoftonline.com" or "login.windows.net";

    /// <summary>
    /// Checks the current origin immediately before entering the requested credential.
    /// </summary>
    private void Submit(string selector, string key)
    {
        var field = ui.Get(selector);
        if (!Trusted(ui.Driver.Url)) throw new InvalidOperationException("Unexpected Microsoft login origin.");
        field.Clear();
        field.SendKeys(Required(key));
        ui.Click(ui.Get("#idSIButton9"));
    }
    /// <summary>
    /// Waits for the Microsoft prompt or an existing session and checks shell
    /// readiness.
    /// </summary>
    public void Login(bool interactive)
    {
        ui.Driver.Navigate().GoToUrl(WebUrl());
        ui.Until(() => ui.Find("#i0116") != null || Search != null, "Microsoft sign-in or Business Central", 60);
        if (ui.Find("#i0116") != null)
        {
            Submit("#i0116", "D365_USERNAME");
            Submit("#i0118", "D365_PASSWORD");
            ui.Until(() =>
            {
                if (ui.Find("#passwordError,#usernameError,#service_exception_message") != null)
                    throw new InvalidOperationException("Microsoft rejected sign-in.");
                if (ui.Find("#idBtn_Back") is { } no && Trusted(ui.Driver.Url) &&
                   Regex.IsMatch(ui.Driver.FindElement(By.TagName("body")).Text,
                    "Stay signed in|Rester connecté|Maintenir la connexion", RegexOptions.IgnoreCase))
                    ui.Click(no);
                return Search != null;
            }, "Complete any interactive Microsoft challenge in Chrome", 90);
        }
        else if (interactive) throw new InvalidOperationException("Interactive login expected.");
        ui.Until(() => Account != null && Search != null, "Account and search", 60);
    }
    /// <summary>
    /// Searches the shell and child frames for sign-out, then checks the Microsoft
    /// response.
    /// </summary>
    public void Logout()
    {
        ui.Click(Account!);
        var logout = ui.Wait(() =>
        {
            ui.Top();
            var link = ui.Find("#mectrl_body_signOut") ?? ui.Find(Ui.ActionsCss, Ui.Exactly("Sign out", "Se déconnecter"));
            if (link != null) return link;
            foreach (var frame in ui.Driver.FindElements(By.TagName("iframe")))
            {
                ui.Top();
                ui.Driver.SwitchTo().Frame(frame);
                if (ui.Find("#mectrl_body_signOut") is { } found) return found;
            }
            return null;
        }, "Sign out");
        ui.Click(logout);
        ui.Top();
        ui.Until(() =>
        {
            if (!Trusted(ui.Driver.Url)) return false;
            var body = ui.Driver.FindElement(By.TagName("body")).Text;
            if (Regex.IsMatch(body, "account to sign out|compte à déconnecter", RegexOptions.IgnoreCase)
               && ui.Find("div,span", Ui.Exactly(Required("D365_USERNAME"))) is { } tile) ui.Click(tile);
            return Account == null && (ui.Find("#i0116") != null ||
                Regex.IsMatch(body, "you( have|.ve| are|.re)? (been )?signed out|successfully signed out|vous (êtes|avez été) déconnecté|déconnexion réussie", RegexOptions.IgnoreCase));
        }, "Logout confirmation", 60);
    }
}
