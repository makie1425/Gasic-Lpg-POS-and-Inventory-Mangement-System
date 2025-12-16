using MySql.Data.MySqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;

namespace GasicLPGMvc.Services
{
    public class DatabaseService
    {
        private readonly string _connectionString;

        // Constructor to initialize _connectionString from appsettings
        public DatabaseService(IConfiguration config)
        {
            // Get the connection string, if not found, throw an exception with a meaningful message
            _connectionString = config.GetConnectionString("DefaultConnection") 
                                ?? throw new ArgumentNullException("DefaultConnection", "Connection string not found in the configuration.");
        }

        // Method to get a new connection to the database
        public MySqlConnection GetConnection()
        {
            return new MySqlConnection(_connectionString);
        }

        // Method to get existing serial numbers for a specific product ID
        public List<string> GetExistingSerialNumbers(long? itemId)
        {
            List<string> serialNumbers = new List<string>();

            if (itemId.HasValue)
            {
                using (var connection = GetConnection())  // Use existing connection method
                {
                    connection.Open();

                    string query = @"
                        SELECT serial_number 
                        FROM tanks 
                        WHERE item_id = @itemId AND is_archived = 0"; // Fetch serial numbers for this product, excluding archived ones

                    using (var cmd = new MySqlCommand(query, connection))
                    {
                        cmd.Parameters.AddWithValue("@itemId", itemId.Value);

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                serialNumbers.Add(reader.GetString("serial_number"));
                            }
                        }
                    }
                }
            }

            return serialNumbers;
        }
        public List<string> GetAllSerialsExceptItem(long? itemId)
{
    var list = new List<string>();

    using var conn = GetConnection();
    conn.Open();

    string sql = @"
        SELECT serial_number 
        FROM tanks 
        WHERE item_id <> @id";

    using var cmd = new MySqlCommand(sql, conn);
    cmd.Parameters.AddWithValue("@id", itemId ?? 0);

    using var r = cmd.ExecuteReader();
    while (r.Read())
    {
        list.Add(r["serial_number"].ToString() ?? "");
    }

    return list;
}

    }
}
