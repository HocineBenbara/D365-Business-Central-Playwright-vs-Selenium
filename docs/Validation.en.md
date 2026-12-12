# Selenium validation results

[Français](Validation.md) · **English** · [Home](../README.en.md)

Built with .NET SDK 9.0.203 and warnings treated as errors. Local tests used Chrome for Testing Headless Shell and ChromeDriver 131.0.6778.204 on Linux. NUnit tests used simulated data and local pages. No Business Central account was used.

| Check | Result |
|---|---|
| Build | 0 errors, 0 warnings |
| TC001 through TC016 discovery | 16 matching names |
| Technical NUnit tests | 31 passed |
| Separate VideoSmoke test | Passed, H.264 MP4 at 1920 × 1080, 2.5 seconds |
| PowerShell comparison | Orchestration checked with simulated TRX results and median calculations verified with synthetic data |
| Selenium connected to CRONUS | Pending Windows execution |
| Playwright vs Selenium on CRONUS | No real benchmark measurements available |

## Local run details

```text
  Passed BlockCustomer [2 s]
  Passed DeleteOnlyMatchingCustomer [176 ms]
  Passed EditableLine [330 ms]
  Passed EditText("Référence externe","QA_ORDER_ABCD123456") [89 ms]
  Passed EditText("City","Quebec") [90 ms]
  Passed InnerFrame [54 ms]
  Passed ListLabels("Customers","Clients") [25 ms]
  Passed ListLabels("Items","Articles") [27 ms]
  Passed ListLabels("Vendors","Fournisseurs") [22 ms]
  Passed ListLabels("Sales Orders","Documents de vente") [25 ms]
  Passed ListSearch [159 ms]
  Passed PostingChoicesOnLocalPage(False,"Livrer") [208 ms]
  Passed PostingChoicesOnLocalPage(True,"Livrer et facturer") [239 ms]
  Passed RejectMismatchedConfirmation [99 ms]
  Passed VerifyOrder("Fact. vente reportée","PS-INV123",True) [48 ms]
  Passed VerifyOrder("Livraison vente reportée","S-SHPT123",False) [41 ms]
  Passed Viewport [14 ms]
  Passed CleanupContinuesAfterFailure [4 ms]
  Passed ExplicitTarget("https://businesscentral.dynamics.com/",False) [1 ms]
  Passed ExplicitTarget("https://businesscentral.dynamics.com/00000000-0000-0000-0000-000000000001/Production",True) [< 1 ms]
  Passed ExplicitTarget("https://example.com/00000000-0000-0000-0000-000000000001/Production",False) [< 1 ms]
  Passed LoginOrigin("https://login.microsoftonline.com/common",True) [< 1 ms]
  Passed LoginOrigin("https://login.microsoftonline.com.invalid/",False) [< 1 ms]
  Passed LoginOrigin("http://login.microsoftonline.com/",False) [< 1 ms]
  Passed LoginOrigin("https://login.microsoftonline.com@untrusted.invalid/",False) [< 1 ms]
  Passed Marker("QA_Client_123456789",True) [< 1 ms]
  Passed Marker("QA_Item_0123456789a",True) [< 1 ms]
  Passed Marker("QA_Vendor_1234abcde",True) [< 1 ms]
  Passed Marker("QA_ORDER_01234ABCDE",True) [< 1 ms]
  Passed Marker("QA_Client_123",False) [< 1 ms]
  Passed Marker("Adatum Corporation",False) [< 1 ms]
```
