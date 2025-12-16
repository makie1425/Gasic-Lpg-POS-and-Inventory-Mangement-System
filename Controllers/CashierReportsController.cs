using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Rendering;
using MySql.Data.MySqlClient;
using ClosedXML.Excel;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Services;
using GasicLPGMvc.Models.ViewModels;

// For PDF
using iTextSharp.text;
using iTextSharp.text.pdf;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("CASHIER")]
    public class CashierReportsController : Controller
    {
        private readonly DatabaseService _db;

        public CashierReportsController(DatabaseService db)
        {
            _db = db;
        }

        // ==========================================
        // CASHIER REPORTS SCREEN  (same design as Admin)
        // ==========================================
        [HttpGet]
        public IActionResult Index(
            DateTime? from,
            DateTime? to,
            int? brandIdFilter,
            int? categoryIdFilter)
        {
            var model = new ReportViewModel();

            // Date defaults (same as Admin)
            DateTime today = DateTime.Today;
            DateTime firstDay = new DateTime(today.Year, today.Month, 1);

            model.From = from ?? firstDay;
            model.To   = to   ?? today;

            // Get current cashier ID from session
            var cashierId = HttpContext.Session.GetInt32("UserId");
            if (cashierId == null)
            {
                TempData["Error"] = "Session expired. Please login again.";
                return RedirectToAction("Login", "Account");
            }

            using var conn = _db.GetConnection();
            conn.Open();

            // Populate Brands
            using (var cmd = new MySqlCommand("SELECT id, name FROM brands ORDER BY name;", conn))
            using (var r = cmd.ExecuteReader())
            {
                model.Brands.Add(new SelectListItem { Value = "", Text = "All Brands" });
                while (r.Read())
                {
                    model.Brands.Add(new SelectListItem
                    {
                        Value = r["id"].ToString(),
                        Text  = r["name"].ToString()
                    });
                }
            }

            // Populate Categories
            using (var cmd = new MySqlCommand("SELECT id, name FROM item_categories ORDER BY name;", conn))
            using (var r = cmd.ExecuteReader())
            {
                model.Categories.Add(new SelectListItem { Value = "", Text = "All Categories" });
                while (r.Read())
                {
                    model.Categories.Add(new SelectListItem
                    {
                        Value = r["id"].ToString(),
                        Text  = r["name"].ToString()
                    });
                }
            }

            // Load rows – but only for THIS cashier
            LoadReportRowsForCashier(
                conn,
                model,
                brandIdFilter,
                categoryIdFilter,
                cashierId.Value
            );

            // Keep selected filters in model
            model.BrandIdFilter    = brandIdFilter;
            model.CategoryIdFilter = categoryIdFilter;

            return View("Reports", model);  // Views/CashierReports/Reports.cshtml
        }

        // ==========================================
        // EXPORT TO PDF (CASHIER) – WITH SERIAL & TYPE
        // ==========================================
        [HttpGet]
        public IActionResult ExportPdf(
            DateTime? from,
            DateTime? to,
            int? brandId,
            int? categoryId)
        {
            var cashierId = HttpContext.Session.GetInt32("UserId");
            if (cashierId == null)
            {
                TempData["Error"] = "Session expired. Please login again.";
                return RedirectToAction("Index");
            }

            var model = BuildReportForExportCashier(
                from,
                to,
                brandId,
                categoryId,
                cashierId.Value
            );

            using (var ms = new MemoryStream())
            {
                var doc    = new Document(PageSize.A4, 36, 36, 36, 36);
                var writer = PdfWriter.GetInstance(doc, ms);

                doc.Open();

                var titleFont  = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
                var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 10);
                var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
                var headerBg   = new BaseColor(229, 247, 223); // #e5f7df

                // Title
                var title = new Paragraph("Cashier Sales Report", titleFont)
                {
                    Alignment    = Element.ALIGN_CENTER,
                    SpacingAfter = 10f
                };
                doc.Add(title);

                // Date range
                var rangeText = new Paragraph(
                    $"From: {model.From:yyyy-MM-dd}   To: {model.To:yyyy-MM-dd}",
                    normalFont
                )
                {
                    Alignment    = Element.ALIGN_CENTER,
                    SpacingAfter = 15f
                };
                doc.Add(rangeText);

                // Table: Invoice, Serial, Type, Date, Amount
                var table = new PdfPTable(5)
                {
                    WidthPercentage = 100
                };
                table.SetWidths(new float[] { 2f, 3f, 2.5f, 2.5f, 2f });

                void AddHeaderCell(string text)
                {
                    var cell = new PdfPCell(new Phrase(text, headerFont))
                    {
                        BackgroundColor     = headerBg,
                        HorizontalAlignment = Element.ALIGN_CENTER,
                        VerticalAlignment   = Element.ALIGN_MIDDLE,
                        Padding             = 4f
                    };
                    table.AddCell(cell);
                }

                // Header row
                AddHeaderCell("Invoice #");
                AddHeaderCell("Serial Numbers");
                AddHeaderCell("Item Type / Category");
                AddHeaderCell("Date / Time");
                AddHeaderCell("Amount");

                void AddCell(string text, int align = Element.ALIGN_LEFT)
                {
                    var cell = new PdfPCell(new Phrase(text ?? "", normalFont))
                    {
                        HorizontalAlignment = align,
                        VerticalAlignment   = Element.ALIGN_MIDDLE,
                        Padding             = 3f
                    };
                    table.AddCell(cell);
                }

                // Data rows
                using (var conn = _db.GetConnection())
                {
                    conn.Open();

                    foreach (var r in model.Rows)
                    {
                        string sql = @"
                            SELECT
                                GROUP_CONCAT(DISTINCT t.serial_number ORDER BY t.serial_number SEPARATOR ', ') AS SerialNumbers,
                                GROUP_CONCAT(DISTINCT i.item_type     ORDER BY i.item_type     SEPARATOR ', ') AS ItemTypes
                            FROM transaction_items ti
                            JOIN transactions tr ON tr.id = ti.transaction_id
                            LEFT JOIN tanks t    ON ti.tank_id = t.id
                            LEFT JOIN items i    ON ti.item_id = i.id
                            WHERE tr.invoice_no = @invoiceNo;
                        ";

                        string serialNumbers = "";
                        string itemTypes     = "";

                        using (var cmd = new MySqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@invoiceNo", r.InvoiceNo);

                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    if (reader["SerialNumbers"] != DBNull.Value)
                                        serialNumbers = reader["SerialNumbers"].ToString();

                                    if (reader["ItemTypes"] != DBNull.Value)
                                        itemTypes = reader["ItemTypes"].ToString();
                                }
                            }
                        }

                        // Invoice
                        AddCell(r.InvoiceNo, Element.ALIGN_LEFT);
                        // Serial numbers
                        AddCell(serialNumbers, Element.ALIGN_LEFT);
                        // Item type(s)
                        AddCell(itemTypes, Element.ALIGN_LEFT);
                        // Date
                        AddCell(r.DateTime.ToString("yyyy-MM-dd HH:mm"), Element.ALIGN_LEFT);
                        // Amount
                        AddCell(r.TotalAmount.ToString("N2"), Element.ALIGN_RIGHT);
                    }
                }

                // Total row
                var empty = new PdfPCell(new Phrase(""))
                {
                    Colspan = 3,
                    Border  = Rectangle.NO_BORDER
                };
                table.AddCell(empty);

                var totalLabelCell = new PdfPCell(new Phrase("TOTAL:", headerFont))
                {
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    VerticalAlignment   = Element.ALIGN_MIDDLE,
                    Padding             = 4f
                };
                table.AddCell(totalLabelCell);

                var totalValueCell = new PdfPCell(new Phrase(model.TotalSales.ToString("N2"), headerFont))
                {
                    HorizontalAlignment = Element.ALIGN_RIGHT,
                    VerticalAlignment   = Element.ALIGN_MIDDLE,
                    Padding             = 4f
                };
                table.AddCell(totalValueCell);

                doc.Add(table);
                doc.Close();
                writer.Close();

                var bytes = ms.ToArray();
                string filename = $"cashier_sales_{model.From:yyyyMMdd}_{model.To:yyyyMMdd}.pdf";

                return File(bytes, "application/pdf", filename);
            }
        }

        // ==========================================
        // EXPORT TO EXCEL (CASHIER) – WITH SERIAL & TYPE
        // ==========================================
        [HttpGet]
        public IActionResult ExportExcel(
            DateTime? from,
            DateTime? to,
            int? brandId,
            int? categoryId)
        {
            var cashierId = HttpContext.Session.GetInt32("UserId");
            if (cashierId == null)
            {
                TempData["Error"] = "Session expired. Please login again.";
                return RedirectToAction("Index");
            }

            var model = BuildReportForExportCashier(
                from,
                to,
                brandId,
                categoryId,
                cashierId.Value
            );

            using (var workbook = new XLWorkbook())
            {
                var sheet = workbook.Worksheets.Add("Sales Report");

                // Header: Invoice, Serial, Type, Date, Amount
                sheet.Cell(1, 1).Value = "Invoice #";             // A
                sheet.Cell(1, 2).Value = "Serial Numbers";        // B
                sheet.Cell(1, 3).Value = "Item Type / Category";  // C
                sheet.Cell(1, 4).Value = "Date / Time";           // D
                sheet.Cell(1, 5).Value = "Amount";                // E

                sheet.Range("A1:E1").Style.Font.Bold = true;
                sheet.Range("A1:E1").Style.Fill.BackgroundColor = XLColor.FromHtml("#e5f7df");

                int row = 2;

                using (var conn = _db.GetConnection())
                {
                    conn.Open();

                    foreach (var r in model.Rows)
                    {
                        string sql = @"
                            SELECT
                                GROUP_CONCAT(DISTINCT t.serial_number ORDER BY t.serial_number SEPARATOR ', ') AS SerialNumbers,
                                GROUP_CONCAT(DISTINCT i.item_type     ORDER BY i.item_type     SEPARATOR ', ') AS ItemTypes
                            FROM transaction_items ti
                            JOIN transactions tr ON tr.id = ti.transaction_id
                            LEFT JOIN tanks t    ON ti.tank_id = t.id
                            LEFT JOIN items i    ON ti.item_id = i.id
                            WHERE tr.invoice_no = @invoiceNo;
                        ";

                        string? serialNumbers = null;
                        string? itemTypes     = null;

                        using (var cmd = new MySqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@invoiceNo", r.InvoiceNo);

                            using (var reader = cmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    if (reader["SerialNumbers"] != DBNull.Value)
                                        serialNumbers = reader["SerialNumbers"].ToString();

                                    if (reader["ItemTypes"] != DBNull.Value)
                                        itemTypes = reader["ItemTypes"].ToString();
                                }
                            }
                        }

                        sheet.Cell(row, 1).Value = r.InvoiceNo;
                        sheet.Cell(row, 2).Value = serialNumbers ?? "";
                        sheet.Cell(row, 3).Value = itemTypes ?? "";
                        sheet.Cell(row, 4).Value = r.DateTime.ToString("yyyy-MM-dd HH:mm");
                        sheet.Cell(row, 5).Value = r.TotalAmount;

                        row++;
                    }
                }

                // TOTAL row
                sheet.Cell(row, 4).Value = "TOTAL:";
                sheet.Cell(row, 5).Value = model.TotalSales;
                sheet.Cell(row, 4).Style.Font.Bold = true;
                sheet.Cell(row, 5).Style.Font.Bold = true;

                sheet.Columns().AdjustToContents();

                using (var stream = new MemoryStream())
                {
                    workbook.SaveAs(stream);
                    var content = stream.ToArray();

                    string filename = $"cashier_sales_{model.From:yyyyMMdd}_{model.To:yyyyMMdd}.xlsx";

                    return File(
                        content,
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                        filename
                    );
                }
            }
        }

        // ==========================================
        // EXPORT CSV (CASHIER) – (simple, no serials)
        // ==========================================
[HttpGet]
public IActionResult ExportCsv(
    DateTime? from,
    DateTime? to,
    int? brandId,
    int? categoryId)
{
    var cashierId = HttpContext.Session.GetInt32("UserId");
    if (cashierId == null)
    {
        TempData["Error"] = "Session expired. Please login again.";
        return RedirectToAction("Index");
    }

    var model = BuildReportForExportCashier(
        from,
        to,
        brandId,
        categoryId,
        cashierId.Value
    );

    // Helper for safe CSV fields
    string CsvEscape(string? value)
    {
        value ??= "";
        if (value.Contains("\"") || value.Contains(",") || value.Contains("\n") || value.Contains("\r"))
        {
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
        return value;
    }

    var sb = new StringBuilder();

    // Same header alignment as Admin: invoice, serial, type, date, amount
    sb.AppendLine("Invoice No,Serial Numbers,Item Type / Category,Date Time,Amount");

    using (var conn = _db.GetConnection())
    {
        conn.Open();

        foreach (var r in model.Rows)
        {
            string sql = @"
                SELECT
                    GROUP_CONCAT(DISTINCT t.serial_number ORDER BY t.serial_number SEPARATOR ', ') AS SerialNumbers,
                    GROUP_CONCAT(DISTINCT i.item_type     ORDER BY i.item_type     SEPARATOR ', ') AS ItemTypes
                FROM transaction_items ti
                JOIN transactions tr ON tr.id = ti.transaction_id
                LEFT JOIN tanks t    ON ti.tank_id = t.id
                LEFT JOIN items i    ON ti.item_id = i.id
                WHERE tr.invoice_no = @invoiceNo;
            ";

            string? serialNumbers = null;
            string? itemTypes     = null;

            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@invoiceNo", r.InvoiceNo);

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        if (reader["SerialNumbers"] != DBNull.Value)
                            serialNumbers = reader["SerialNumbers"].ToString();

                        if (reader["ItemTypes"] != DBNull.Value)
                            itemTypes = reader["ItemTypes"].ToString();
                    }
                }
            }

             sb.AppendLine(
                $"{CsvEscape(r.InvoiceNo)}," +
                $"{CsvEscape(serialNumbers)}," +
                $"{CsvEscape(itemTypes)}," +
                $"{CsvEscape($"'{r.DateTime:yyyy-MM-dd HH:mm}")}," +
                $"{r.TotalAmount}"


            );
        }
    }

    string filename = $"cashier_sales_{model.From:yyyyMMdd}_{model.To:yyyyMMdd}.csv";

    return File(
        Encoding.UTF8.GetBytes(sb.ToString()),
        "text/csv",
        filename
    );
}


        // ==========================================
        // Helpers for Cashier-only report
        // ==========================================
        private ReportViewModel BuildReportForExportCashier(
            DateTime? from,
            DateTime? to,
            int? brandId,
            int? categoryId,
            int cashierId)
        {
            var model = new ReportViewModel();

            DateTime today = DateTime.Today;
            DateTime firstDay = new DateTime(today.Year, today.Month, 1);

            model.From = from ?? firstDay;
            model.To   = to   ?? today;

            using var conn = _db.GetConnection();
            conn.Open();

            LoadReportRowsForCashier(
                conn,
                model,
                brandId,
                categoryId,
                cashierId
            );

            return model;
        }

        private void LoadReportRowsForCashier(
            MySqlConnection conn,
            ReportViewModel model,
            int? brandId,
            int? categoryId,
            int cashierId)
        {
            string baseWhere = "t.trans_date BETWEEN @from AND @to AND t.cashier_id = @cashierId";
            string subWhere  = "ti.transaction_id = t.id";
            bool useSub = false;

            if (brandId.HasValue)
            {
                subWhere += " AND i.brand_id = @brandId";
                useSub = true;
            }

            if (categoryId.HasValue)
            {
                subWhere += " AND EXISTS (SELECT 1 FROM item_categories ic WHERE ic.id = @categoryId AND ic.name = i.item_type)";
                useSub = true;
            }

            string whereClause = baseWhere;

            if (useSub)
            {
                string subquery = $@"
SELECT 1
FROM transaction_items ti
JOIN items i ON ti.item_id = i.id
WHERE {subWhere}";
                whereClause += $" AND EXISTS ({subquery})";
            }

            // MAIN TRANSACTIONS (cashier)
            string sql = $@"
SELECT 
    t.id,
    t.invoice_no,
    t.trans_date,
    t.payment_method,
    t.total_amount
FROM transactions t
WHERE {whereClause}
ORDER BY t.trans_date DESC;";

            using (var cmd = new MySqlCommand(sql, conn))
            {
                cmd.Parameters.AddWithValue("@from",      model.From);
                cmd.Parameters.AddWithValue("@to",        model.To.AddDays(1).AddSeconds(-1));
                cmd.Parameters.AddWithValue("@cashierId", cashierId);

                if (brandId.HasValue)
                    cmd.Parameters.AddWithValue("@brandId", brandId.Value);
                if (categoryId.HasValue)
                    cmd.Parameters.AddWithValue("@categoryId", categoryId.Value);

                using var r = cmd.ExecuteReader();

                model.Rows = new List<ReportRow>();
                model.TotalSales        = 0;
                model.TotalTransactions = 0;

                while (r.Read())
                {
                    var row = new ReportRow
                    {
                        Id          = Convert.ToInt64(r["id"]),
                        InvoiceNo   = r["invoice_no"].ToString() ?? "",
                        DateTime    = Convert.ToDateTime(r["trans_date"]),
                        Payment     = r["payment_method"].ToString() ?? "",
                        TotalAmount = Convert.ToDecimal(r["total_amount"])
                    };

                    model.Rows.Add(row);
                    model.TotalSales        += row.TotalAmount;
                    model.TotalTransactions++;
                }
            }

            // TOTALS FOR RANGE (cashier)
            string sqlTotal = $@"
SELECT 
    COALESCE(SUM(t.total_amount), 0) AS total_sales,
    COUNT(*) AS total_transactions
FROM transactions t
WHERE {whereClause};";

            using (var cmd = new MySqlCommand(sqlTotal, conn))
            {
                cmd.Parameters.AddWithValue("@from",      model.From);
                cmd.Parameters.AddWithValue("@to",        model.To.AddDays(1).AddSeconds(-1));
                cmd.Parameters.AddWithValue("@cashierId", cashierId);

                if (brandId.HasValue)
                    cmd.Parameters.AddWithValue("@brandId", brandId.Value);
                if (categoryId.HasValue)
                    cmd.Parameters.AddWithValue("@categoryId", categoryId.Value);

                using var r2 = cmd.ExecuteReader();
                if (r2.Read())
                {
                    model.TotalSales        = r2.GetDecimal("total_sales");
                    model.TotalTransactions = r2.GetInt32("total_transactions");
                }
            }

            // RETURNED TANKS (same as Admin, date range only)
            string returnedTanksSql = @"
                SELECT rt.tank_id, t.serial_number, b.name AS brand_name, rt.return_date
                FROM return_logs rt
                JOIN tanks t ON rt.tank_id = t.id
                JOIN items i ON t.item_id = i.id
                JOIN brands b ON i.brand_id = b.id
                WHERE rt.return_date BETWEEN @from AND @to
                ORDER BY rt.return_date DESC;";

            using (var cmdRt = new MySqlCommand(returnedTanksSql, conn))
            {
                cmdRt.Parameters.AddWithValue("@from", model.From);
                cmdRt.Parameters.AddWithValue("@to",   model.To.AddDays(1).AddSeconds(-1));

                using var r3 = cmdRt.ExecuteReader();
                model.ReturnedTanks = new List<ReturnedTankReportRow>();

                while (r3.Read())
                {
                    var returnedTankRow = new ReturnedTankReportRow
                    {
                        TankId       = Convert.ToInt32(r3["tank_id"]),
                        SerialNumber = r3["serial_number"].ToString() ?? "",
                        BrandName    = r3["brand_name"].ToString() ?? "",
                        ReturnDate   = Convert.ToDateTime(r3["return_date"])
                    };

                    model.ReturnedTanks.Add(returnedTankRow);
                }
            }
        }
    }
}
