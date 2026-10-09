using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Spreadsheet;
using GroceryShop.Application.DTOs;
using GroceryShop.Application.Interfaces;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using MimeKit;



namespace GroceryShop.Infrastructure.Services;

// ============================================================
// JWT Service
// ============================================================
public interface IJwtService
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(UserDto user);
    string GenerateRefreshToken();
}

public class JwtService : IJwtService
{
    private readonly IConfiguration _config;

    public JwtService(IConfiguration config) => _config = config;

    public (string Token, DateTime ExpiresAt) GenerateAccessToken(UserDto user)
    {
        var jwtSection = _config.GetSection("Jwt");
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSection["Secret"]!));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var expiresAt = DateTime.UtcNow.AddMinutes(double.Parse(jwtSection["ExpiryMinutes"] ?? "60"));

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, user.Email),
            new Claim(ClaimTypes.Role, user.RoleName),
            new Claim("fullName", user.FullName),
            new Claim("roleId", user.RoleId.ToString()),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: jwtSection["Issuer"],
            audience: jwtSection["Audience"],
            claims: claims,
            expires: expiresAt,
            signingCredentials: creds);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }

    public string GenerateRefreshToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(64);
        return Convert.ToBase64String(bytes);
    }
}

// ============================================================
// Email Service (MailKit / SMTP)
// ============================================================
public class EmailService : IEmailService
{
    private readonly IConfiguration _config;
    private readonly ILogger<EmailService> _logger;

    public EmailService(IConfiguration config, ILogger<EmailService> logger)
    { _config = config; _logger = logger; }

    public async Task SendAsync(string to, string subject, string htmlBody, CancellationToken ct = default)
    {
        try
        {
            var smtp = _config.GetSection("Smtp");
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(smtp["FromEmail"] ?? "noreply@groceryshop.com"));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;
            message.Body = new TextPart("html") { Text = htmlBody };

            using var client = new SmtpClient();
            await client.ConnectAsync(smtp["Host"], int.Parse(smtp["Port"] ?? "587"),
                SecureSocketOptions.StartTls, ct);
            if (!string.IsNullOrEmpty(smtp["Username"]))
                await client.AuthenticateAsync(smtp["Username"], smtp["Password"], ct);
            await client.SendAsync(message, ct);
            await client.DisconnectAsync(true, ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to {To}", to);
        }
    }

    public Task SendOrderConfirmationAsync(string to, string customerName, string orderNumber, decimal total, CancellationToken ct = default)
    {
        string html = $"""
            <h2>Order Confirmed — {orderNumber}</h2>
            <p>Dear {customerName},</p>
            <p>Your order <strong>{orderNumber}</strong> has been placed successfully.</p>
            <p>Total: <strong>₹{total:N2}</strong></p>
            <p>We'll notify you when it ships. Thank you for shopping with FreshMart!</p>
            """;
        return SendAsync(to, $"Order Confirmed: {orderNumber}", html, ct);
    }

    public Task SendLowStockAlertAsync(string to, IEnumerable<string> productNames, CancellationToken ct = default)
    {
        var list = string.Join("", productNames.Select(p => $"<li>{p}</li>"));
        string html = $"<h2>Low Stock Alert</h2><p>The following products are running low:</p><ul>{list}</ul>";
        return SendAsync(to, "Low Stock Alert", html, ct);
    }
}

// ============================================================
// Excel Service (OpenXML — no third-party PDF)
// ============================================================


public class ExcelService : IExcelService
{
    public byte[] GenerateSalesReport(SalesReportDto report, DateTime startDate, DateTime endDate)
    {
        using var ms = new MemoryStream();
        using var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook);

        var wb = doc.AddWorkbookPart();
        wb.Workbook = new Workbook();
        var sheets = wb.Workbook.AppendChild(new Sheets());

        // Summary sheet
        var wsPart = wb.AddNewPart<WorksheetPart>();
        wsPart.Worksheet = new Worksheet(new SheetData());
        var sheet = new Sheet { Id = doc.WorkbookPart!.GetIdOfPart(wsPart), SheetId = 1, Name = "Summary" };
        sheets.Append(sheet);
        var sd = wsPart.Worksheet.GetFirstChild<SheetData>()!;

        AddRow(sd, 1, new[] { "FreshMart — Sales Report" });
        AddRow(sd, 2, new[] { $"Period: {startDate:dd MMM yyyy} – {endDate:dd MMM yyyy}" });
        AddRow(sd, 4, new[] { "Metric", "Value" });
        AddRow(sd, 5, new[] { "Total Orders", report.TotalOrders.ToString() });
        AddRow(sd, 6, new[] { "Total Revenue", $"₹{report.TotalRevenue:N2}" });
        AddRow(sd, 7, new[] { "Total Tax", $"₹{report.TotalTax:N2}" });
        AddRow(sd, 8, new[] { "Total Discounts", $"₹{report.TotalDiscounts:N2}" });
        AddRow(sd, 9, new[] { "Avg Order Value", $"₹{report.AvgOrderValue:N2}" });
        AddRow(sd, 10, new[] { "Delivered Orders", report.DeliveredOrders.ToString() });
        AddRow(sd, 11, new[] { "Cancelled Orders", report.CancelledOrders.ToString() });

        // Top products sheet
        var wsPart2 = wb.AddNewPart<WorksheetPart>();
        wsPart2.Worksheet = new Worksheet(new SheetData());
        sheets.Append(new Sheet { Id = doc.WorkbookPart.GetIdOfPart(wsPart2), SheetId = 2, Name = "Top Products" });
        var sd2 = wsPart2.Worksheet.GetFirstChild<SheetData>()!;
        AddRow(sd2, 1, new[] { "Product", "SKU", "Qty Sold", "Revenue" });
        uint r = 2;
        foreach (var p in report.TopProducts)
            AddRow(sd2, r++, new[] { p.Name, p.SKU, p.TotalQtySold.ToString("N2"), $"₹{p.TotalRevenue:N2}" });

        wb.Workbook.Save();
        doc.Dispose();
        return ms.ToArray();
    }

    public byte[] GenerateInventoryReport(IEnumerable<InventoryValuationDto> items)
    {
        using var ms = new MemoryStream();
        using var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook);
        var wb = doc.AddWorkbookPart();
        wb.Workbook = new Workbook();
        var sheets = wb.Workbook.AppendChild(new Sheets());
        var wsPart = wb.AddNewPart<WorksheetPart>();
        wsPart.Worksheet = new Worksheet(new SheetData());
        sheets.Append(new Sheet { Id = doc.WorkbookPart!.GetIdOfPart(wsPart), SheetId = 1, Name = "Inventory" });
        var sd = wsPart.Worksheet.GetFirstChild<SheetData>()!;

        AddRow(sd, 1, new[] { "Product", "SKU", "Category", "Stock Qty", "Cost Price", "Selling Price", "Cost Value", "Retail Value", "Potential Profit", "Status" });
        uint r = 2;
        foreach (var i in items)
            AddRow(sd, r++, new[] { i.Name, i.SKU, i.CategoryName,
                i.StockQuantity.ToString("N2"), $"₹{i.CostPrice:N2}", $"₹{i.SellingPrice:N2}",
                $"₹{i.CostValue:N2}", $"₹{i.RetailValue:N2}", $"₹{i.PotentialProfit:N2}", i.StockStatus });

        wb.Workbook.Save();
        return ms.ToArray();
    }

    public byte[] GenerateOrderInvoice(OrderDto order, string storeName, string storeAddress, string currency)
    {
        using var ms = new MemoryStream();
        using var doc = SpreadsheetDocument.Create(ms, SpreadsheetDocumentType.Workbook);
        var wb = doc.AddWorkbookPart();
        wb.Workbook = new Workbook();
        var sheets = wb.Workbook.AppendChild(new Sheets());
        var wsPart = wb.AddNewPart<WorksheetPart>();
        wsPart.Worksheet = new Worksheet(new SheetData());
        sheets.Append(new Sheet { Id = doc.WorkbookPart!.GetIdOfPart(wsPart), SheetId = 1, Name = "Invoice" });
        var sd = wsPart.Worksheet.GetFirstChild<SheetData>()!;

        AddRow(sd, 1, new[] { storeName });
        AddRow(sd, 2, new[] { storeAddress });
        AddRow(sd, 4, new[] { "INVOICE" });
        AddRow(sd, 5, new[] { "Order Number:", order.OrderNumber });
        AddRow(sd, 6, new[] { "Date:", order.CreatedAt.ToString("dd MMM yyyy") });
        AddRow(sd, 7, new[] { "Customer:", order.CustomerName });
        AddRow(sd, 9, new[] { "Item", "Qty", "Unit Price", "Tax%", "Total" });

        uint r = 10;
        foreach (var item in order.Items)
            AddRow(sd, r++, new[] { item.ProductName, item.Quantity.ToString("N2"),
                $"{currency}{item.UnitPrice:N2}", $"{item.TaxPct}%", $"{currency}{item.LineTotal:N2}" });

        r++;
        AddRow(sd, r++, new[] { "", "", "", "Subtotal:", $"{currency}{order.SubTotal:N2}" });
        AddRow(sd, r++, new[] { "", "", "", "Discount:", $"-{currency}{order.DiscountAmount:N2}" });
        AddRow(sd, r++, new[] { "", "", "", "Delivery:", $"{currency}{order.DeliveryCharge:N2}" });
        AddRow(sd, r++, new[] { "", "", "", "Tax:", $"{currency}{order.TaxAmount:N2}" });
        AddRow(sd, r,   new[] { "", "", "", "TOTAL:", $"{currency}{order.TotalAmount:N2}" });

        wb.Workbook.Save();
        return ms.ToArray();
    }

    public IEnumerable<(string Name, string SKU, decimal CostPrice, decimal SellingPrice, decimal Stock)> ParseProductImport(Stream stream)
    {
        var results = new List<(string, string, decimal, decimal, decimal)>();
        using var doc = SpreadsheetDocument.Open(stream, false);
        var wb = doc.WorkbookPart!;
        var ws = wb.WorksheetParts.First().Worksheet;
        var rows = ws.Descendants<Row>().Skip(1); // skip header

        var sharedStrings = wb.SharedStringTablePart?.SharedStringTable;

        foreach (var row in rows)
        {
            var cells = row.Elements<Cell>().ToList();
            string GetVal(int idx)
            {
                if (idx >= cells.Count) return "";
                var c = cells[idx];
                var v = c.CellValue?.Text ?? "";
                if (c.DataType?.Value == CellValues.SharedString && sharedStrings != null)
                    v = sharedStrings.ElementAt(int.Parse(v)).InnerText;
                return v;
            }
            results.Add((GetVal(0), GetVal(1),
                decimal.TryParse(GetVal(2), out var cp) ? cp : 0,
                decimal.TryParse(GetVal(3), out var sp) ? sp : 0,
                decimal.TryParse(GetVal(4), out var st) ? st : 0));
        }
        return results;
    }

    private static void AddRow(SheetData sd, uint rowIndex, string[] values)
    {
        var row = new Row { RowIndex = rowIndex };
        for (int i = 0; i < values.Length; i++)
        {
            var colLetter = ((char)('A' + i)).ToString();
            row.AppendChild(new Cell
            {
                CellReference = $"{colLetter}{rowIndex}",
                DataType = CellValues.InlineString,
                InlineString = new InlineString { Text = new Text(values[i]) }
            });
        }
        sd.Append(row);
    }
}

// ============================================================
// Local File Storage Service
// ============================================================
public class LocalFileStorageService : IFileStorageService
{
    private readonly IConfiguration _config;
    private readonly ILogger<LocalFileStorageService> _logger;

    public LocalFileStorageService(IConfiguration config, ILogger<LocalFileStorageService> logger)
    { _config = config; _logger = logger; }

    public async Task<string> UploadAsync(Stream stream, string fileName, string folder, CancellationToken ct = default)
    {
        string uploadRoot = _config["FileStorage:Root"] ?? "wwwroot/uploads";
        string dir = Path.Combine(uploadRoot, folder);
        Directory.CreateDirectory(dir);

        string ext = Path.GetExtension(fileName);
        string uniqueName = $"{Guid.NewGuid():N}{ext}";
        string fullPath = Path.Combine(dir, uniqueName);

        using var fs = File.Create(fullPath);
        await stream.CopyToAsync(fs, ct);

        string baseUrl = _config["FileStorage:BaseUrl"] ?? "/uploads";
        return $"{baseUrl}/{folder}/{uniqueName}";
    }

    public Task DeleteAsync(string fileUrl, CancellationToken ct = default)
    {
        string uploadRoot = _config["FileStorage:Root"] ?? "wwwroot/uploads";
        string baseUrl = _config["FileStorage:BaseUrl"] ?? "/uploads";
        string localPath = fileUrl.Replace(baseUrl, uploadRoot).Replace('/', Path.DirectorySeparatorChar);
        if (File.Exists(localPath)) File.Delete(localPath);
        return Task.CompletedTask;
    }
}
