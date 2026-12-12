# Shared test scenarios

[Français](Scenarios.md) · **English** · [Home](../README.en.md)

| NUnit identifier | Main check | Automated comparison |
|---|---|---|
| `TC001_Login` | Interactive sign-in and account and search controls | Yes |
| `TC002_Logout` | Sign-out and Microsoft confirmation | Yes |
| `TC003_Create_Customer` | Create and find a QA customer | No |
| `TC004_Search_Customer` | Find the configured customer | Yes |
| `TC005_Edit_Customer` | Verify the updated city after reopening | No |
| `TC006_Block_Customer` | Set the QA customer’s Blocked field to All | No |
| `TC007_Create_Sales_Order` | Create and reopen a sales order | No |
| `TC008_Add_Sales_Order_Line` | Verify the item and quantity of 1 after reopening | No |
| `TC009_Release_Sales_Order` | Release the order and reopen it during cleanup | No |
| `TC010_Ship_Order` | Post a shipment and match it to the order | No |
| `TC011_Invoice_Order` | Post shipment and invoice, then match the invoice to the order | No |
| `TC012_Create_Item` | Create the item card | No |
| `TC013_Search_Item` | Find the item by number | Yes |
| `TC014_Edit_Item_Price` | Verify the unit price of 42 after reopening | No |
| `TC015_Create_Vendor` | Create the vendor | No |
| `TC016_Search_Vendor` | Find the vendor | Yes |

Both suites include the read-only checks VerifyExistingShipment and VerifyExistingInvoice. Local technical tests differ in number between engines and are excluded from the benchmark.
