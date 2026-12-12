# Business Central · Playwright vs Selenium

[Français](README.md) · **English**

Two independent C# test suites exercise the same 16 Microsoft Dynamics 365 Business Central scenarios using NUnit and .NET 9. Playwright V5.10 is the reference implementation. Selenium uses ChromeDriver and explicit waits. Both suites target the English and Canadian French interfaces of the CRONUS Canada, Inc. demo company.

[Scenario matrix](docs/Scenarios.en.md) · [Validation results](docs/Validation.en.md) · [Playwright](Playwright/README.en.md) · [Selenium](Selenium/README.en.md)

## Getting started on Windows

Install the .NET 9 SDK and Google Chrome. Selenium Manager looks for a compatible driver on first use. Package restore and driver downloads require network access. Open PowerShell in the folder containing this README.

```powershell
Set-Location .\Selenium
dotnet build
dotnet test --settings selenium.runsettings --filter "TestCategory=Unit|TestCategory=UiContract"
```

These tests run on local pages. To record video, install FFmpeg with libx264 and add it to PATH. Run the video check separately.

```powershell
ffmpeg -version
dotnet test --settings selenium.runsettings --filter "Name=VideoSmoke"
```

The recording goes to `Test_Results/smoke.mp4`. If FFmpeg is unavailable, set `D365_VIDEO=off` in your private `.env` before running connected tests.

## First connected test

From the Selenium folder, copy your existing private Playwright configuration. Adjust the source path as needed. Keep credentials out of Git.

```powershell
Copy-Item 'D:\Projet\Era\ERA-D365-V5-UI\.env' .\.env
$env:D365_ALLOW_MUTATION = 'false'
$env:D365_ALLOW_POSTING = 'false'
$env:D365_REUSE_AUTH = 'false'
dotnet test --settings selenium.runsettings --filter "Name=TC001_Login"
```

For a new setup, copy `.env.example` to `.env` and enter credentials locally. PowerShell environment variables take precedence. Keep Chrome open if Microsoft requests interactive confirmation. Review recordings for personal information before sharing.

## Comparative Report

[Playwright vs Selenium on Dynamics 365 Business Central](docs/Comparison.en.md)

## 🎬 Video Demonstrations

Explore 14 automated test scenarios executed with
Playwright in Microsoft Dynamics 365 Business Central.

[▶ Watch Playwright test execution videos](Playwright/Videos/)

## Comparing the suites

Use the same private configuration in both folders. The script verifies that both files are identical. You can also use environment variables alone if neither folder contains a .env file. Run these commands from Selenium.

```powershell
Copy-Item .\.env ..\Playwright\.env
.\Compare.ps1 -Rounds 1 -SearchOnly
.\Compare.ps1 -Rounds 3
```

To use an existing Playwright project, replace the last command with the following one.

```powershell
.\Compare.ps1 -Playwright 'D:\Projet\Era\ERA-D365-V5-UI' -Rounds 3
```

Both suites run sequentially in visible Chrome. During the comparison, the script disables video, demonstration delays, session reuse and business data changes. It restores the original environment variables afterward and leaves the original settings files intact. The execution order alternates each round. Each scenario starts a fresh login. Three full rounds involve 30 test executions. Stop if Microsoft throttles sign-ins.

Results appear in a timestamped folder under `Selenium/Test_Results/Comparison`.

- `runs.csv` contains one row per scenario, engine and round.
- `summary.csv` lists successful runs, totals and median durations in milliseconds. PW stands for Playwright and SE for Selenium.
- `Pairs` counts rounds where both engines passed. A blank median indicates that no valid pair was available.
- TRX files provide detailed results for troubleshooting.

NUnit timings include sign-in, browser activity, screenshots and teardown. The engines manage browser lifecycles differently. The results describe these implementations in your environment. For a portfolio, document the machine, network, versions, language, rounds, results and limitations. Avoid drawing conclusions from a single run.

## Scope and evidence

Use the scenario matrix and validation results linked above to distinguish local checks from connected runs. The archive contains no sign-in credentials. Historical Playwright logs cover earlier executions and cannot establish comparative performance.
