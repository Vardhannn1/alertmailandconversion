using System;
using CsvHelper;
using Npgsql;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using System.Linq;

class Program
{
    static void Main(string[] args)
    {
        Console.WriteLine("Checking stopped machines...");

        string connectionString =
            "Server=localhost\\SQLEXPRESS;" +
            "Database=IDX_Playbook;" +
            "Trusted_Connection=True;" +
            "TrustServerCertificate=True;";

        var monitoringService =
            new MachineStatusAlert.Services.MonitoringService(connectionString);

        var emailService =
            new MachineStatusAlert.Services.EmailService(
                smtpHost: "smtp.gmail.com",
                smtpPort: 587,
                fromEmail: "daytonatest023@gmail.com",
                fromPassword: "xxfvomtoklhztwlf",
                toEmail: "vigneshviggi6762@gmail.com"
            );

        var stoppedMachines =
            monitoringService.GetStoppedMachinesOverOneHour();

        Console.WriteLine($"Found {stoppedMachines.Count} stopped machines");

        if (stoppedMachines.Count > 0)
        {
            Console.WriteLine("Sending summary alert...");
            emailService.SendStoppedMachinesSummary(stoppedMachines);
        }

        Console.WriteLine("Email test completed.");

        // ================= CSV IMPORT =================

        Console.WriteLine("Starting Dynamic CSV → PostgreSQL Import...");

        string pgConnectionString =
            "Host=localhost;" +
            "Port=5432;" +
            "Username=postgres;" +
            "Password=postgres;" +
            "Database=postgres;";

        string csvPath = @"C:\Users\Sreevardhan\Downloads\20250111.csv";

        DynamicCsvToPostgres(pgConnectionString, csvPath);

        Console.WriteLine("Dynamic CSV import completed.");
    }



    // ================= FINAL CSV IMPORT METHOD =================

    static void DynamicCsvToPostgres(string connString, string csvPath)
    {
        using var reader = new StreamReader(csvPath);
        using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

        csv.Read();
        csv.ReadHeader();

        var headers = csv.HeaderRecord;

        string tableName = "csv_import_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");

        var safeColumns = headers
            .Select((h, index) =>
            {
                var cleaned = Regex.Replace(h.Trim().ToLower(), @"[^a-z0-9_]", "_");

                if (string.IsNullOrWhiteSpace(cleaned))
                    cleaned = "col_" + index;

                if (char.IsDigit(cleaned[0]))
                    cleaned = "c_" + cleaned;

                return cleaned;
            })
            .ToList();

        using var conn = new NpgsqlConnection(connString);
        conn.Open();

        // ===== CREATE TABLE =====
        var createQuery = new StringBuilder();
        createQuery.Append($"CREATE TABLE \"{tableName}\" (");

        for (int i = 0; i < safeColumns.Count; i++)
        {
            createQuery.Append($"\"{safeColumns[i]}\" TEXT");

            if (i < safeColumns.Count - 1)
                createQuery.Append(",");
        }

        createQuery.Append(");");

        Console.WriteLine(createQuery.ToString());

        using (var cmd = new NpgsqlCommand(createQuery.ToString(), conn))
        {
            cmd.ExecuteNonQuery();
        }

        // ===== INSERT DATA =====
        while (csv.Read())
        {
            var insertQuery = new StringBuilder();
            insertQuery.Append($"INSERT INTO \"{tableName}\" VALUES (");

            for (int i = 0; i < headers.Length; i++)
            {
                insertQuery.Append($"@p{i}");

                if (i < headers.Length - 1)
                    insertQuery.Append(",");
            }

            insertQuery.Append(");");

            using var insertCmd = new NpgsqlCommand(insertQuery.ToString(), conn);

            for (int i = 0; i < headers.Length; i++)
            {
                insertCmd.Parameters.AddWithValue($"p{i}",
                    csv.GetField(i) ?? "");
            }

            insertCmd.ExecuteNonQuery();
        }

        Console.WriteLine($"Table Created: {tableName}");
    }
}
