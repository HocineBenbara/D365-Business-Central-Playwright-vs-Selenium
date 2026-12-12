# Selenium WebDriver · CRONUS Canada

[Français](README.md) · **English** · [Home](../README.en.md)

The [main README](../README.en.md) covers setup and benchmarking. Run the commands below from the Selenium folder.

## Architecture

- `Tests/BaseTest.cs` creates a Chrome session, collects evidence and manages cleanup.
- `Pages/Ui.cs` centralizes WebDriverWait, iframe switching and Selenium interactions. A DOM script reads control labels in a single request. Clicks and typing use WebDriver.
- `Pages/LoginPage.cs` handles Microsoft sign-in and checks the origin before entering credentials.
- `Pages/RoleCenterPage.cs` verifies the company and opens lists. EntityPage handles record cards.
- SalesOrderPage and PostedDocumentPage handle order lines, posting and matching posted documents to their source orders.
- `Helpers/Video.cs` samples the Chrome viewport through its local debugging protocol and sends frames to FFmpeg. Playwright uses its own video recorder.

## Settings

`selenium.runsettings` opens a visible browser and adds a 500 ms delay before major interactions. The target viewport is 1920 × 1080. HTML reports, PNG screenshots, MP4 recordings and records.txt go into Test_Results. D365_VIDEO accepts always, failures or off. In failures mode, successful recordings are deleted after the test. Set FFMPEG_PATH to the full path of ffmpeg.exe when needed. CHROME_BINARY and CHROMEDRIVER_DIR override the browser executable and driver directory. Use the same stable Chrome installation for both engines.

D365_REUSE_AUTH=true uses a dedicated Chrome profile in .auth for business tests. Keep it false for benchmarking. Authentication tests always use a fresh profile. Keep profiles and raw evidence private.

## Targeted runs

```powershell
dotnet test --settings selenium.runsettings --filter "TestCategory=Authentication"
dotnet test --settings selenium.runsettings --filter "Name=TC004_Search_Customer|Name=TC013_Search_Item|Name=TC016_Search_Vendor"
```

Write tests require D365_ALLOW_MUTATION=true and a URL matching `https://businesscentral.dynamics.com/TENANT_GUID/Production` without query parameters. The company must be CRONUS Canada, Inc. Keep D365_ALLOW_POSTING=false for ordinary creation and editing. Start with TC003 using demo data only.

```powershell
dotnet test --settings selenium.runsettings --filter "Name=TC003_Create_Customer"
```

Check the deletion log before continuing. Cleanup rejects records with a different marker. Failures before tagging or ambiguous confirmation messages can leave records behind. Verify their identity manually against the log and CRONUS.

TC010 and TC011 require explicit selection and D365_ALLOW_POSTING=true. Each execution can create permanent documents. TC011 creates its own order, ships it and invoices it. Automatic deletion stops once posting is requested. Check existing documents before retrying. Automatic lookup inspects up to ten visible documents with S-SHPT or PS-INV numbers.

## Checking existing documents without posting again

Set D365_SHIPMENT_NO and D365_SHIPMENT_ORDER_NO for shipments, or D365_INVOICE_NO and D365_INVOICE_ORDER_NO for invoices. The check compares the document and source order numbers. It does not validate taxes or amounts.

```powershell
dotnet test --settings selenium.runsettings --filter "Name=VerifyExistingShipment"
dotnet test --settings selenium.runsettings --filter "Name=VerifyExistingInvoice"
```
