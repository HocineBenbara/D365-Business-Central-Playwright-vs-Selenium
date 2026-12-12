# V5.10 — Business Central / CRONUS Canada

[Français](README.md) · **English** · [Home](../README.en.md)

## Upgrading from V5

Extract to a separate folder. To update an existing project, replace Pages and Tests together, including Pages/Labels.cs. Keep backups outside the project to avoid duplicate C# definitions. Keep .env private. Change D365_ITEM_NO from 1000 to 1936-S. The previous check showed 81 units on hand. Verify availability at the relevant location before shipping.

For a standalone installation, copy .env.example to .env and set credentials locally. This project uses .NET 9 and Playwright.NUnit 1.55.0. Run `dotnet build`. If Chromium 1187 is missing, run the following command in PowerShell.

~~~powershell
powershell.exe -File .\bin\Debug\net9.0\playwright.ps1 install chromium
~~~

## Suggested checks

~~~powershell
dotnet test --settings playwright.runsettings --filter "Name=TC004_Search_Customer"
dotnet test --settings playwright.runsettings --filter "TestCategory=ReadOnly"
dotnet test --settings playwright.runsettings --filter "TestCategory=Authentication"
dotnet test --settings playwright.runsettings --filter "TestCategory=Unit|TestCategory=UiContract|TestCategory=PortfolioCheck"
~~~

## Coverage and limitations

- TC001 and TC002 cover sign-in and the Microsoft confirmation “You signed out of your account”.
- TC004, TC013 and TC016 search existing records. Navigation tries dashboard shortcuts first, then global search using the business menu language and alternate labels. Forms use the same aliases.
- TC003, TC005, TC006, TC012, TC014 and TC015 use bilingual record cards. Template codes remain unchanged. Prompts, mandatory fields and permissions can vary by profile.
- TC007 through TC009 use the sales order list, card, lines, order heading, status and Home menu. Test_Results records QA_ markers and identifiers. Failures before tagging can leave records behind. Check the log before retrying. Cleanup rejects mismatched markers.
- TC010 and TC011 require explicit selection. Verify posting prompts and page labels in your CRONUS profile. TC011 creates a separate order and posts both shipment and invoice. Check posted documents even if the test fails. No automatic reversal occurs.
- Writes require `https://businesscentral.dynamics.com/TENANT_GUID/Production` with the actual tenant GUID, D365_ALLOW_MUTATION=true and the dedicated demo company. Posting also requires D365_ALLOW_POSTING=true. The example disables both flags. PowerShell variables override .env. Start cleanup checks with Name=TC003_Create_Customer.
- Verification.txt records local checks. Test discovery alone does not establish a connected pass. The historical browser inspection was read-only. The connected Windows suite was not run as part of that check.

[Invoice verification guide](CORRECTIF.en.md)
