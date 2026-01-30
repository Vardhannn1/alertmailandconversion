using Microsoft.Data.SqlClient;
using MachineStatusAlert.Models;

namespace MachineStatusAlert.Services;

public class MonitoringService
{
    private readonly string _connectionString;

    public MonitoringService(string connectionString)
    {
        _connectionString = connectionString;
    }

    public List<MachineStatus> GetStoppedMachinesOverOneHour()
    {
        var machines = new List<MachineStatus>();

        // Using DB VIEW 
        string query = @"
            SELECT
                id,
                Customer,
                Location,
                ServerName,
                IpAdress,
                Parameter,
                Value,
                Lastupdatetime
            FROM vw_StoppedMachinesForAlert";

        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(query, connection);

        connection.Open();
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            machines.Add(new MachineStatus
            {
                Id = reader.GetInt32(0),
                Customer = reader.GetString(1),
                Location = reader.GetString(2),
                ServerName = reader.GetString(3),
                IpAdress = reader.GetString(4),
                MachineName = reader.GetString(5),
                Status = reader.GetString(6),
                LastUpdateTime = reader.GetDateTime(7)
            });
        }
        return machines;
    }
}