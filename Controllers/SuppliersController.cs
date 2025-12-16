using Microsoft.AspNetCore.Mvc;
using GasicLPGMvc.Filters;
using GasicLPGMvc.Services;
using GasicLPGMvc.Models.ViewModels;
using MySql.Data.MySqlClient;

namespace GasicLPGMvc.Controllers
{
    [AuthorizeRole("ADMIN")]
    public class SuppliersController : Controller
    {
        private readonly DatabaseService _db;

        public SuppliersController(DatabaseService db)
        {
            _db = db;
        }

        // =========================
        // INDEX: LIST + FORM
        // =========================
        public IActionResult Index(string? search)
        {
            var suppliers = new List<SupplierListItem>();

            using var conn = _db.GetConnection();
            conn.Open();

            // NOTE: ina-assume ko na table: suppliers
            // columns: id, supplier_name, contact_person, contact_no, address, remarks
            string sql = @"
                SELECT 
                    id,
                    supplier_name,
                    contact_person,
                    contact_no,
                    address,
                    remarks
                FROM suppliers
                WHERE 1 = 1
            ";

            if (!string.IsNullOrWhiteSpace(search))
            {
                sql += " AND (supplier_name LIKE @term OR contact_person LIKE @term OR contact_no LIKE @term) ";
            }

            sql += " ORDER BY supplier_name;";

            using (var cmd = new MySqlCommand(sql, conn))
            {
                if (!string.IsNullOrWhiteSpace(search))
                    cmd.Parameters.AddWithValue("@term", "%" + search + "%");

                using var r = cmd.ExecuteReader();
                while (r.Read())
                {
                    suppliers.Add(new SupplierListItem
                    {
                        Id            = Convert.ToInt32(r["id"]),
                        SupplierName  = r["supplier_name"].ToString() ?? "",
                        ContactPerson = r["contact_person"] == DBNull.Value ? null : r["contact_person"].ToString(),
                        ContactNo     = r["contact_no"] == DBNull.Value ? null : r["contact_no"].ToString(),
                        Address       = r["address"] == DBNull.Value ? null : r["address"].ToString(),
                        Remarks       = r["remarks"] == DBNull.Value ? null : r["remarks"].ToString()
                    });
                }
            }

            ViewBag.Search = search ?? "";
            return View(suppliers);
        }

        // =========================
        // SAVE: ADD / UPDATE
        // =========================
        [HttpPost]
        public IActionResult Save(
            int? Id,
            string SupplierName,
            string? ContactPerson,
            string? ContactNo,
            string? Address,
            string? Remarks)
        {
            if (string.IsNullOrWhiteSpace(SupplierName))
            {
                TempData["Error"] = "Supplier name is required.";
                return RedirectToAction("Index");
            }

            using var conn = _db.GetConnection();
            conn.Open();

            if (Id == null || Id == 0)
            {
                // INSERT
                string insertSql = @"
                    INSERT INTO suppliers
                        (supplier_name, contact_person, contact_no, address, remarks)
                    VALUES
                        (@name, @contact, @contactNo, @address, @remarks);
                ";

                using var cmd = new MySqlCommand(insertSql, conn);
                cmd.Parameters.AddWithValue("@name", SupplierName.Trim());
                cmd.Parameters.AddWithValue("@contact", (object?)ContactPerson ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@contactNo", (object?)ContactNo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@address", (object?)Address ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@remarks", (object?)Remarks ?? DBNull.Value);

                try
                {
                    cmd.ExecuteNonQuery();
                    TempData["Success"] = "Supplier added successfully!";
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Error adding supplier: " + ex.Message;
                }
            }
            else
            {
                // UPDATE
                string updateSql = @"
                    UPDATE suppliers
                    SET 
                        supplier_name  = @name,
                        contact_person = @contact,
                        contact_no     = @contactNo,
                        address        = @address,
                        remarks        = @remarks
                    WHERE id = @id;
                ";

                using var cmd = new MySqlCommand(updateSql, conn);
                cmd.Parameters.AddWithValue("@id", Id.Value);
                cmd.Parameters.AddWithValue("@name", SupplierName.Trim());
                cmd.Parameters.AddWithValue("@contact", (object?)ContactPerson ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@contactNo", (object?)ContactNo ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@address", (object?)Address ?? DBNull.Value);
                cmd.Parameters.AddWithValue("@remarks", (object?)Remarks ?? DBNull.Value);

                try
                {
                    int rows = cmd.ExecuteNonQuery();
                    if (rows > 0)
                        TempData["Success"] = "Supplier updated successfully!";
                    else
                        TempData["Error"] = "Supplier not found or not updated.";
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Error updating supplier: " + ex.Message;
                }
            }

            return RedirectToAction("Index");
        }

        // =========================
        // DELETE
        // =========================
        [HttpPost]
        public IActionResult Delete(int id)
        {
            if (id <= 0)
            {
                TempData["Error"] = "Please select a supplier to delete.";
                return RedirectToAction("Index");
            }

            using var conn = _db.GetConnection();
            conn.Open();

            string sql = "DELETE FROM suppliers WHERE id=@id;";
            using var cmd = new MySqlCommand(sql, conn);
            cmd.Parameters.AddWithValue("@id", id);

            try
            {
                cmd.ExecuteNonQuery();
                TempData["Success"] = "Supplier deleted successfully!";
            }
            catch (Exception ex)
            {
                TempData["Error"] = "Error deleting supplier: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}
