namespace Getinge_Translation_Planner.Services;

using Getinge_Translation_Planner.DataModels;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
//using Org.BouncyCastle.Asn1;
//using Org.BouncyCastle.Security;

public class EmailService(IConfiguration config)
{
    // The Getinge Translation Service Email, used for sending emails to clients
    private readonly string _getingeEmailAddress = config["Email:Address"]!;
    private readonly string _getingeEmailPassword = config["Email:AppPasswordKey"]!;
    private readonly string _getingeEmailDisplayName = config["Email:DisplayName"]!;

    private string _smtpHost = "smtp.gmail.com";
    private int _smtpPort = 587;
    private SecureSocketOptions _smtpOptions = SecureSocketOptions.StartTls;

    private async Task<bool> SendEmailAsyncInternal(string recipientEmail, string emailTitle, string emailBody)
    {
        // Catch EVERY potential escaping exception.
        try
        {
            MimeMessage message = new MimeMessage();
            // We catch high risk exceptions like recipient email being invalid.
            message.From.Add(new MailboxAddress(_getingeEmailDisplayName, _getingeEmailAddress));
            try
            {
                message.To.Add(MailboxAddress.Parse(recipientEmail));
            }
            catch (MimeKit.ParseException ex)
            {
                Console.WriteLine("Error in parsing the recipientEmail");
                Console.WriteLine(ex.GetType().Name);
                Console.WriteLine(ex.Message);
                return false;
            }

            message.Subject = emailTitle;
            message.Body = new TextPart("plain") { Text = emailBody };

            using SmtpClient smtp = new SmtpClient();

            // establish a secure connection to googles simple mail transfer protocol
            await smtp.ConnectAsync(_smtpHost, _smtpPort, _smtpOptions);

            await smtp.AuthenticateAsync(_getingeEmailAddress, _getingeEmailPassword);

            // We catch high risk exceptions regarding actually sending the email.
            try
            {
                await smtp.SendAsync(message);
            }
            catch(Exception ex)
            {
                Console.WriteLine("Error in sending the email");
                Console.WriteLine(ex.GetType().Name);
                Console.WriteLine(ex.Message);
                return false;
            }

            await smtp.DisconnectAsync(true);
        }
        catch(Exception ex)
        {
            Console.WriteLine("Error somewhere in SendEmailAsyncInternal");
            Console.WriteLine(ex.GetType().Name);
            Console.WriteLine(ex.Message);
            return false;
        }
        return true;
    }

    /// <summary>
    /// Send a customized mail to a specified recipient email
    /// Returns true if successful
    /// </summary>
    /// <param name="recipientEmail">The recipient Email</param>
    /// <param name="emailTitle">The recipient Title text of the email</param>
    /// <param name="emailBody">The main Body text of the Email</param>
    public async Task<bool> SendEmailAsync(string recipientEmail, string emailTitle, string emailBody)
    {
        bool result = false;
        // for safety ensure any uncaught exception is caught here.
        try
        {
            result = await SendEmailAsyncInternal(recipientEmail, emailTitle, emailBody);
        } 
        catch (Exception ex)
        {
            Console.WriteLine(ex.GetType().Name);
            Console.WriteLine(ex.Message);
        }
       return result;
    }

    /// <summary>
    /// Send a default message to the recipient about a translation being finished.
    /// </summary>
    /// <param name="data">A TranslationEmailData object</param>
    public async Task<bool> NotifyTranslationFinished(TranslationEmailData data)
    {
        // should get these values from the class instance or a passed document class instance later.
        string _username = data.Username;
        string _document_name = data.DocumentName;
        string _crowdin_document_link = data.CrowdinDocumentLink;
        string _recipient_email = data.ReceiverEmail;

        string title = "Your document has finished translating!";
        string body = $"Hi {_username}!\nyour document {_document_name} has finished translating!\nYou can find it at: {_crowdin_document_link}";
        bool result = await SendEmailAsyncInternal(_recipient_email, title, body);
        return result;
    }

    /// <summary>
    /// Send a default message to the recipient about a translation being scheduled.
    /// </summary>
    /// <param name="data">A TranslationEmailData object</param>
    public async Task<bool> NotifyTranslationScheduled(TranslationEmailData data)
    {
        // should get these values from the class instance or a passed document class instance later.
        string _username = data.Username;
        string _document_name = data.DocumentName;
        string _crowdin_document_link = data.CrowdinDocumentLink;
        string _translation_date = data.TranslationDate; 
        string _recipient_email = data.ReceiverEmail;

        string title = "Your document has been scheduled for translation!";
        string body = $"Hi {_username}!\nyour document {_document_name} has been scheduled for translation at {_translation_date},\nto inspect it's status view it at: {_crowdin_document_link}";
        bool result = await SendEmailAsyncInternal(_recipient_email, title, body);
        return result;
    }

    /// <summary>
    /// Send a default message to the recipient about a not enough tokens being available for translation.
    /// </summary>
    /// <param name="data">A TranslationEmailData object</param>
    /// <param name="tokenData">A CrowdinTokenEmailData object</param>
    public async Task<bool> NotifyNotEnoughTokens(TranslationEmailData data, CrowdinTokenEmailData tokenData)
    {
        string _username = data.Username;
        string _document_name = data.DocumentName;
        string _recipient_email = data.ReceiverEmail;

        int _crowdin_tokens_owned = tokenData.TokensOwned;
        int _crowdin_tokens_required = tokenData.TokensRequired;

        string title = "Your document has been scheduled for translation!";
        string body = $"Hi {_username}!\nwe regret to inform you that you do not have enough crowdin tokens to translate {_document_name}, tokens: {_crowdin_tokens_owned} / {_crowdin_tokens_required}";
        
        bool result = await SendEmailAsyncInternal(_recipient_email, title, body);
        return result;
    }

    public Task<bool> NotifyTaskUpdated(string username, string recipientEmail, string documentName, string change) =>
        SendEmailAsync(recipientEmail, "Your translation task has been updated",
            $"Hi {username}!\nyour translation task for {documentName} has been updated by a coordinator.\n{change}");

    public Task<bool> NotifyTaskDeleted(string username, string recipientEmail, string documentName) =>
        SendEmailAsync(recipientEmail, "Your translation task has been deleted",
            $"Hi {username}!\nyour translation task for {documentName} has been deleted by a coordinator.");

    /// <summary>
    /// Send a generic error message to the recipient
    /// </summary>
    /// <param name="data">A TranslationEmailData object</param>
    public async Task<bool> NotifyGenericError(TranslationEmailData data)
    {
        string _username = data.Username;
        string _recipient_email = data.ReceiverEmail;

        string title = "An error occurred in your request!";
        string body = $"Hi {_username}!\nwe regret to inform you that an error occured,\nplease try again later.";
        
        bool result = await SendEmailAsyncInternal(_recipient_email, title, body);
        return result;
    }
}
