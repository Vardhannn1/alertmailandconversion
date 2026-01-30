using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using MachineStatusAlert.Models;
using System.Text;

namespace MachineStatusAlert.Services;


/// Responsible for sending email alerts related to machine status.
/// This service formats and delivers alert emails using SMTP (MailKit).

public class EmailService
{
    private readonly string _fromEmail;
    private readonly string _fromPassword;
    private readonly string _toEmail;

    // Email configuration is injected to keep this service reusable
    // and environment-agnostic (dev / test / prod).
    public EmailService(
        string smtpHost,
        int smtpPort,
        string fromEmail,
        string fromPassword,
        string toEmail)
    {
        _fromEmail = fromEmail;
        _fromPassword = fromPassword;
        _toEmail = toEmail;
    }

   
    /// Sends a single summary email containing all machines
    /// that have been in STOPPED state for more than the threshold.
   
    public void SendStoppedMachinesSummary(List<MachineStatus> machines)
    {
        // Guard clause: nothing to send, so exit early
        if (machines == null || machines.Count == 0)
            return;

        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(_fromEmail));
        message.To.Add(MailboxAddress.Parse(_toEmail));
        message.Subject = $"ALERT: {machines.Count} Machines STOPPED";

        // Build table rows dynamically for each stopped machine
        var rows = new StringBuilder();

        foreach (var m in machines)
        {
            rows.Append($@"
                <tr>
                    <td>{m.Id}</td>
                    <td>{m.MachineName}</td>
                    <td style='color:#c0392b;font-weight:bold;'>STOPPED</td>
                    <td>{m.LastUpdateTime:dd-MMM-yyyy HH:mm}</td>
                </tr>");
        }

        // HTML email body with minimal styling for readability
        var htmlBody = $@"
<!DOCTYPE html>
<html>
<head>
<style>
    body {{
        font-family: Arial, sans-serif;
        background-color: #f4f6f8;
        padding: 20px;
    }}
    .card {{
        background: #ffffff;
        border-radius: 10px;
        padding: 20px;
        max-width: 900px;
        margin: auto;
        box-shadow: 0 4px 12px rgba(0,0,0,0.1);
    }}
    h2 {{
        color: #c0392b;
        margin-bottom: 15px;
    }}
    table {{
        width: 100%;
        border-collapse: collapse;
    }}
    th {{
        background-color: #2c3e50;
        color: white;
        padding: 10px;
        text-align: left;
    }}
    td {{
        padding: 10px;
        border-bottom: 1px solid #ddd;
    }}
    tr:hover {{
        background-color: #f1f1f1;
    }}
    .footer {{
        margin-top: 15px;
        font-size: 12px;
        color: #666;
    }}
</style>
</head>

<body>
    <div class='card'>
        <h2>Machine Down Alert</h2>

        <table>
            <thead>
                <tr>
                    <th>ID</th>
                    <th>Machine</th>
                    <th>Status</th>
                    <th>Since</th>
                </tr>
            </thead>
            <tbody>
                {rows}
            </tbody>
        </table>

        <div class='footer'>
            Total stopped machines: <b>{machines.Count}</b><br/>
            Immediate attention required.
        </div>
    </div>
</body>
</html>";

        // HTML content is explicitly set for email clients
        message.Body = new TextPart("html")
        {
            Text = htmlBody
        };

        // SMTP connection and send using MailKit
        using var client = new SmtpClient();
        client.Connect("smtp.gmail.com", 587, SecureSocketOptions.StartTls);
        client.Authenticate(_fromEmail, _fromPassword);
        client.Send(message);
        client.Disconnect(true);
    }
}