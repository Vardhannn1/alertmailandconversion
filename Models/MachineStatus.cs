namespace MachineStatusAlert.Models;

public class MachineStatus
{
    public int Id { get; set; }
    public string Customer { get; set; }
    public string Location { get; set; }
    public string ServerName { get; set; }
    public string IpAdress { get; set; }
    public string MachineName { get; set; }
    public string Status { get; set; }
    public DateTime LastUpdateTime { get; set; }
}