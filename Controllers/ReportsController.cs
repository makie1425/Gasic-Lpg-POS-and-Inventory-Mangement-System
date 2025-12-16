    using System;
    using System.Collections.Generic;
    using System.Text;
    using System.IO;
    using Microsoft.AspNetCore.Mvc;
    using GasicLPGMvc.Filters;
    using GasicLPGMvc.Services;
    using GasicLPGMvc.Models.ViewModels;
    using MySql.Data.MySqlClient;
    using Microsoft.AspNetCore.Mvc.Rendering;
    using ClosedXML.Excel;
    using System.IO;
    using iTextSharp.text;
    using iTextSharp.text.pdf;
    using MySql.Data.MySqlClient;


    namespace GasicLPGMvc.Controllers
    {
        [AuthorizeRole("ADMIN", "CASHIER")]
        public class ReportsController : Controller
        {
            private readonly DatabaseService _db;

            public ReportsController(DatabaseService db)
            {
                _db = db;
            }

            [HttpGet]
            public IActionResult Index(
                DateTime? from,
                DateTime? to,
                int? itemIdFilter,
                int? brandIdFilter,
                int? categoryIdFilter)
            {
                var model = new ReportViewModel();

                DateTime today = DateTime.Today;
                DateTime firstDay = new DateTime(today.Year, today.Month, 1);

                model.From = from ?? firstDay;
                model.To = to ?? today;

                using var conn = _db.GetConnection();
                conn.Open();

                using (var cmd = new MySqlCommand("SELECT id, item_name FROM items ORDER BY item_name;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    model.Items.Add(new SelectListItem { Value = "", Text = "All Items" });
                    while (r.Read())
                    {
                        model.Items.Add(new SelectListItem
                        {
                            Value = r["id"].ToString(),
                            Text = r["item_name"].ToString()
                        });
                    }
                }

                using (var cmd = new MySqlCommand("SELECT id, name FROM brands ORDER BY name;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    model.Brands.Add(new SelectListItem { Value = "", Text = "All Brands" });
                    while (r.Read())
                    {
                        model.Brands.Add(new SelectListItem
                        {
                            Value = r["id"].ToString(),
                            Text = r["name"].ToString()
                        });
                    }
                }

                using (var cmd = new MySqlCommand("SELECT id, name FROM item_categories ORDER BY name;", conn))
                using (var r = cmd.ExecuteReader())
                {
                    model.Categories.Add(new SelectListItem { Value = "", Text = "All Categories" });
                    while (r.Read())
                    {
                        model.Categories.Add(new SelectListItem
                        {
                            Value = r["id"].ToString(),
                            Text = r["name"].ToString()
                        });
                    }
                }

                LoadReportRows(conn, model, itemIdFilter, brandIdFilter, categoryIdFilter);

                model.ItemIdFilter = itemIdFilter;
                model.BrandIdFilter = brandIdFilter;
                model.CategoryIdFilter = categoryIdFilter;

                return View("Reports", model);
            }
[HttpGet]
public IActionResult ExportPdf(
    DateTime? from,
    DateTime? to,
    int? itemId,
    int? brandId,
    int? categoryId)
{
    var model = BuildReportForExport(from, to, itemId, brandId, categoryId);

    using (var ms = new MemoryStream())
    {
        // A4 PDF document
        var doc    = new Document(PageSize.A4, 36, 36, 36, 36);
        var writer = PdfWriter.GetInstance(doc, ms);

        doc.Open();

        // ====== FONTS ======
        var titleFont   = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
        var normalFont  = FontFactory.GetFont(FontFactory.HELVETICA, 10);
        var headerFont  = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10);
        var headerBg    = new BaseColor(229, 247, 223); // #e5f7df

        // ====== TITLE ======
        var title = new Paragraph("Sales Report", titleFont)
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

        // ====== TABLE (Invoice, Serial, Type, Date, Amount) ======
        var table = new PdfPTable(5)
        {
            WidthPercentage = 100
        };
        table.SetWidths(new float[] { 2f, 3f, 2.5f, 2.5f, 2f });

        // Helper: header cell
        void AddHeaderCell(string text)
        {
            var cell = new PdfPCell(new Phrase(text, headerFont))
            {
                BackgroundColor      = headerBg,
                HorizontalAlignment  = Element.ALIGN_CENTER,
                VerticalAlignment    = Element.ALIGN_MIDDLE,
                Padding              = 4f
            };
            table.AddCell(cell);
        }

        // Header row
        AddHeaderCell("Invoice #");              // 1
        AddHeaderCell("Serial Numbers");         // 2
        AddHeaderCell("Item Type / Category");   // 3
        AddHeaderCell("Date / Time");            // 4
        AddHeaderCell("Amount");                 // 5

        // Helper: normal cell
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

        // ====== DATA ROWS ======
        using (var conn = _db.GetConnection())
        {
            conn.Open();

            foreach (var r in model.Rows)
            {
                // Query serial numbers + item types for this invoice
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

                // A: Invoice
                AddCell(r.InvoiceNo, Element.ALIGN_LEFT);

                // B: Serial numbers (blank for non-LPG)
                AddCell(serialNumbers, Element.ALIGN_LEFT);

                // C: Item type(s)
                AddCell(itemTypes, Element.ALIGN_LEFT); 

                // D: Date / Time
                AddCell(r.DateTime.ToString("yyyy-MM-dd HH:mm"), Element.ALIGN_LEFT);

                // E: Amount
                AddCell(r.TotalAmount.ToString("N2"), Element.ALIGN_RIGHT);
            }
        }

        // ====== TOTAL ROW ======
        // Empty cells (Invoice, Serial, Type)
        var empty = new PdfPCell(new Phrase(""))
        {
            Colspan = 3,
            Border  = Rectangle.NO_BORDER
        };
        table.AddCell(empty);

        // "TOTAL:" label
        var totalLabelCell = new PdfPCell(new Phrase("TOTAL:", headerFont))
        {
            HorizontalAlignment = Element.ALIGN_RIGHT,
            VerticalAlignment   = Element.ALIGN_MIDDLE,
            Padding             = 4f
        };
        table.AddCell(totalLabelCell);

        // Total value
        var totalValueCell = new PdfPCell(new Phrase(model.TotalSales.ToString("N2"), headerFont))
        {
            HorizontalAlignment = Element.ALIGN_RIGHT,
            VerticalAlignment   = Element.ALIGN_MIDDLE,
            Padding             = 4f
        };
        table.AddCell(totalValueCell);

        // Add the table to the document
        doc.Add(table);

        // ====== FOOTER (Generated Date/Time and Username/Role) ======
        var userName = HttpContext.Session.GetString("Username") ?? "Unknown User";  // Get the logged-in username
        var userRole = HttpContext.Session.GetString("Role") ?? "Unknown Role";  // Get the logged-in user role

        // Construct the footer text
        var footerText = new Paragraph($"Generated on: {DateTime.Now:yyyy-MM-dd HH:mm}")
        {
            Alignment    = Element.ALIGN_RIGHT,
            SpacingBefore = 10f
        };
        doc.Add(footerText);

        // Add "by [username]" to the footer below the generated date
        var userText = new Paragraph($"by {userName} ({userRole})", normalFont)
        {
            Alignment    = Element.ALIGN_RIGHT
        };
        doc.Add(userText);

        doc.Close();            // flush to MemoryStream
        writer.Close();         // just to be clean

        var bytes = ms.ToArray();
        string filename = $"sales_report_{model.From:yyyyMMdd}_{model.To:yyyyMMdd}.pdf";

        return File(bytes, "application/pdf", filename);
    }
}




        [HttpGet]
    public IActionResult ExportExcel(
        DateTime? from,
        DateTime? to,
        int? itemId,
        int? brandId,
        int? categoryId)
    {
        var model = BuildReportForExport(from, to, itemId, brandId, categoryId);

        using (var workbook = new XLWorkbook())
        {
            var sheet = workbook.Worksheets.Add("Sales Report");

            // ===== HEADER (alignment: Invoice, Serial, Type, Date, Amount) =====
            sheet.Cell(1, 1).Value = "Invoice #";           // A
            sheet.Cell(1, 2).Value = "Serial Numbers";      // B
            sheet.Cell(1, 3).Value = "Item Type / Category"; // C
            sheet.Cell(1, 4).Value = "Date / Time";         // D
            sheet.Cell(1, 5).Value = "Amount";              // E

            sheet.Range("A1:E1").Style.Font.Bold = true;
            sheet.Range("A1:E1").Style.Fill.BackgroundColor = XLColor.FromHtml("#e5f7df");

            int row = 2;

            using (var conn = _db.GetConnection())
            {
                conn.Open();

                foreach (var r in model.Rows)
                {
                    // ========== Get serial numbers + item types per Invoice ==========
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
                    string? itemTypes = null;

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

                    // ===== WRITE ROW (A–E) =====
                    sheet.Cell(row, 1).Value = r.InvoiceNo;                        // Invoice
                    sheet.Cell(row, 2).Value = serialNumbers ?? "";                // Serial Numbers
                    sheet.Cell(row, 3).Value = itemTypes ?? "";                    // Type / Category
                    sheet.Cell(row, 4).Value = r.DateTime.ToString("yyyy-MM-dd HH:mm"); // Date / Time
                    sheet.Cell(row, 5).Value = r.TotalAmount;                      // Amount

                    row++;
                }
            }

            // ===== TOTAL ROW =====
            sheet.Cell(row, 4).Value = "TOTAL:";
            sheet.Cell(row, 5).Value = model.TotalSales;
            sheet.Cell(row, 4).Style.Font.Bold = true;
            sheet.Cell(row, 5).Style.Font.Bold = true;

            sheet.Columns().AdjustToContents();

            using (var stream = new MemoryStream())
            {
                workbook.SaveAs(stream);
                var content = stream.ToArray();

                string filename = $"sales_report_{model.From:yyyyMMdd}_{model.To:yyyyMMdd}.xlsx";

                return File(
                    content,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    filename
                );
            }
        }
    }


 [HttpGet]
public IActionResult ExportCsv(
    DateTime? from,
    DateTime? to,
    int? itemId,
    int? brandId,
    int? categoryId)
{
    var model = BuildReportForExport(from, to, itemId, brandId, categoryId);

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

    // Header: invoice, serial, type, date, amount
    sb.AppendLine("Invoice No,Serial Numbers,Item Type / Category,Date Time,Amount");

    using (var conn = _db.GetConnection())
    {
        conn.Open();

        foreach (var r in model.Rows)
        {
            // Get serial numbers + item types for this invoice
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

    string filename = $"sales_report_{model.From:yyyyMMdd}_{model.To:yyyyMMdd}.csv";

    return File(
        Encoding.UTF8.GetBytes(sb.ToString()),
        "text/csv",
        filename
    );
}


            private ReportViewModel BuildReportForExport(
                DateTime? from,
                DateTime? to,
                int? itemId,
                int? brandId,
                int? categoryId)
            {
                var model = new ReportViewModel();

                DateTime today = DateTime.Today;
                DateTime firstDay = new DateTime(today.Year, today.Month, 1);

                model.From = from ?? firstDay;
                model.To = to ?? today;

                using var conn = _db.GetConnection();
                conn.Open();

                LoadReportRows(conn, model, itemId, brandId, categoryId);

                return model;
            }

        private void LoadReportRows(
        MySqlConnection conn,
        ReportViewModel model,
        int? itemId,
        int? brandId,
        int? categoryId)
    {
        string baseWhere = "t.trans_date BETWEEN @from AND @to";
        string subWhere = "ti.transaction_id = t.id";
        bool useSub = false;

        if (itemId.HasValue)
        {
            subWhere += " AND i.id = @itemId";
            useSub = true;
        }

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

        // SQL to fetch transaction data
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
            cmd.Parameters.AddWithValue("@from", model.From);
            cmd.Parameters.AddWithValue("@to", model.To.AddDays(1).AddSeconds(-1));

            if (itemId.HasValue)
                cmd.Parameters.AddWithValue("@itemId", itemId.Value);
            if (brandId.HasValue)
                cmd.Parameters.AddWithValue("@brandId", brandId.Value);
            if (categoryId.HasValue)
                cmd.Parameters.AddWithValue("@categoryId", categoryId.Value);

            using var r = cmd.ExecuteReader();

            model.Rows = new List<ReportRow>();
            model.TotalSales = 0;
            model.TotalTransactions = 0;

            while (r.Read())
            {
                var row = new ReportRow
                {
                    Id = Convert.ToInt64(r["id"]),
                    InvoiceNo = r["invoice_no"].ToString() ?? "",
                    DateTime = Convert.ToDateTime(r["trans_date"]),
                    Payment = r["payment_method"].ToString() ?? "",
                    TotalAmount = Convert.ToDecimal(r["total_amount"]),
                    
                };

                model.Rows.Add(row);
                model.TotalSales += row.TotalAmount;
                model.TotalTransactions++;
            }
        }

        // SQL to get total sales and transactions
        string sqlTotal = $@"
    SELECT 
        COALESCE(SUM(t.total_amount), 0) AS total_sales,
        COUNT(*) AS total_transactions
    FROM transactions t
    WHERE {whereClause};";

        using (var cmd = new MySqlCommand(sqlTotal, conn))
        {
            cmd.Parameters.AddWithValue("@from", model.From);
            cmd.Parameters.AddWithValue("@to", model.To.AddDays(1).AddSeconds(-1));

            if (itemId.HasValue)
                cmd.Parameters.AddWithValue("@itemId", itemId.Value);
            if (brandId.HasValue)
                cmd.Parameters.AddWithValue("@brandId", brandId.Value);
            if (categoryId.HasValue)
                cmd.Parameters.AddWithValue("@categoryId", categoryId.Value);

            using var r2 = cmd.ExecuteReader();

            if (r2.Read())
            {
                model.TotalSales = r2.GetDecimal("total_sales");
                model.TotalTransactions = r2.GetInt32("total_transactions");
            }
        }

        // Fetch returned tanks from return_logs table
        string returnedTanksSql = @"
            SELECT rt.tank_id, t.serial_number, b.name AS brand_name, rt.return_date
            FROM return_logs rt
            JOIN tanks t ON rt.tank_id = t.id
            JOIN items i ON t.item_id = i.id
            JOIN brands b ON i.brand_id = b.id
            WHERE rt.return_date BETWEEN @from AND @to
            ORDER BY rt.return_date DESC;";

        using (var cmd = new MySqlCommand(returnedTanksSql, conn))
        {
            cmd.Parameters.AddWithValue("@from", model.From);
            cmd.Parameters.AddWithValue("@to", model.To.AddDays(1).AddSeconds(-1));

            using var r = cmd.ExecuteReader();
            model.ReturnedTanks = new List<ReturnedTankReportRow>();
            while (r.Read())
            {
                var returnedTankRow = new ReturnedTankReportRow
                {
                    TankId = Convert.ToInt32(r["tank_id"]),
                    SerialNumber = r["serial_number"].ToString(),
                    BrandName = r["brand_name"].ToString(),
                    ReturnDate = Convert.ToDateTime(r["return_date"])
                };

                model.ReturnedTanks.Add(returnedTankRow);
            }
        }
    }
        }
    }