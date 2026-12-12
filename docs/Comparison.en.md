# Playwright or Selenium for Business Central?

[Français](Comparison.md) · **English** · [Home](../README.en.md)

**I prefer Playwright for this suite.** Business Central loads forms inside an iframe and replaces some read-only cells with input fields when clicked. Playwright locators make these transitions easier to follow. In Selenium, I centralized explicit waits and frame switching in a shared class. My preference reflects code readability and integration effort. Execution times still need to be measured.

## What the tests revealed

Both suites implement the [same 16 scenarios](Scenarios.en.md) in C# using NUnit and the Page Object Model. Three situations encountered in CRONUS Canada, Inc. illustrate the design decisions.

| Situation | Playwright | Selenium |
|---|---|---|
| TC004 · Find a customer | The form locator retains the iframe context through `FrameLocator`. | The driver returns to the main page and enters the iframe with `SwitchTo().Frame()`. |
| TC008 · Enter a sales line | The test clicks the read-only cell and locates the editable control. | The test clicks the cell and uses `WebDriverWait` to detect the active input in the grid. |
| TC010 and TC011 · Find a posted document | Separate shipment and invoice page objects verify the source order number. | A shared page object verifies both document types, reducing duplication in this part of the project. |

## The most useful lesson

During TC011, the Playwright test failed after requesting invoice posting. Searching by the QA reference returned no rows. Opening the invoice in Business Central revealed the expected order number. Running the scenario again could have created a second invoice.

I separated posting from verification. Both suites provide `VerifyExistingInvoice` and `VerifyExistingShipment`. These read-only tests check the document number and its source order number. They let me investigate a failure without repeating the transaction. Amounts and taxes are outside the scope of this check.

## Results and limitations

- **Playwright** — The standard suite passed in CRONUS. Separate checks confirmed the shipment and invoice. Full runs of TC010 and TC011 after the fixes still need confirmation.
- **Selenium** — All 31 local technical tests and the video check passed. Connected scenario results in CRONUS still need to be documented. [Validation details](Validation.en.md)
- **Video** — Playwright records WebM directly. The Selenium implementation produces MP4 through Chrome and FFmpeg, adding a setup dependency.

### Measuring performance

From the Selenium directory, run `./Compare.ps1 -Rounds 3` in PowerShell with identical private settings in both projects. The script alternates execution order and disables recording, demonstration delays and session reuse.

The comparison covers sign-in, sign-out and searches for customers, items and vendors. Report each tool’s pass rate for each scenario and compare median durations only for rounds where both tools passed. Timings include sign-in and browser setup. No live comparative timings have been published yet.
