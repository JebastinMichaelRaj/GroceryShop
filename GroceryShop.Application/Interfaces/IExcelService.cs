using GroceryShop.Application.DTOs;

namespace GroceryShop.Application.Interfaces;

/// <summary>
/// Excel report generation and product import via OpenXML.
/// No third-party PDF libraries — all output is .xlsx.
/// </summary>
public interface IExcelService
{
    /// <summary>Generate sales summary report workbook as byte array.</summary>
    byte[] GenerateSalesReport(SalesReportDto report, DateTime startDate, DateTime endDate);

    /// <summary>Generate inventory valuation workbook as byte array.</summary>
    byte[] GenerateInventoryReport(IEnumerable<InventoryValuationDto> items);

    /// <summary>Generate order invoice workbook as byte array.</summary>
    byte[] GenerateOrderInvoice(OrderDto order, string storeName, string storeAddress, string currency);

    /// <summary>Parse bulk product import from an uploaded Excel stream.</summary>
    IEnumerable<(string Name, string SKU, decimal CostPrice, decimal SellingPrice, decimal Stock)> ParseProductImport(Stream stream);
}
//public interface IExcelService
//{
//    byte[] GenerateSalesReport(SalesReportDto report, DateTime startDate, DateTime endDate);
//    byte[] GenerateInventoryReport(IEnumerable<InventoryValuationDto> items);
//    byte[] GenerateOrderInvoice(OrderDto order, string storeName, string storeAddress, string currency);
//    IEnumerable<(string Name, string SKU, decimal CostPrice, decimal SellingPrice, decimal Stock)> ParseProductImport(Stream stream);
//}