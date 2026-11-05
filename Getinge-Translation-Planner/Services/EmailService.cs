namespace Getinge_Translation_Planner.Services;

using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Org.BouncyCastle.Security;

public class EmailService(IConfiguration config)
{
    private readonly string _getingeEmailAddress = config["Email:Address"]!;
    private readonly string _getingeEmailPassword = config["Email:AppPasswordKey"]!;
    private readonly string _getingeEmailDisplayName= config["Email:DisplayName"]!;

    public async Task SendEmailAsync(string recipientEmail, string emailTitle, string emailBody)
    {
        MimeMessage message = new MimeMessage();

        message.From.Add(new MailboxAddress(_getingeEmailDisplayName, _getingeEmailAddress));
        message.To.Add(MailboxAddress.Parse(recipientEmail));

        message.Subject = emailTitle;
        message.Body = new TextPart("plain") { Text = emailBody };

        using SmtpClient smtp = new SmtpClient();

        // establish a secure connection to googles simple mail transfer protocol
        await smtp.ConnectAsync("smtp.gmail.com", 587, SecureSocketOptions.StartTls);

        await smtp.AuthenticateAsync(_getingeEmailAddress, _getingeEmailPassword);

        await smtp.SendAsync(message);

        await smtp.DisconnectAsync(true);
    }
}