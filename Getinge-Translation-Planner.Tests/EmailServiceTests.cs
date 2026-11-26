
using Microsoft.Extensions.Configuration;
using MailKit.Security;
using Getinge_Translation_Planner.DataModels;
using Shouldly;
using Xunit;
using Getinge_Translation_Planner.Services;

public class EmailServiceTests
{
    private readonly EmailService _emailService;

    public EmailServiceTests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:Address"] = "noreply.getinge.tp@gmail.com",
                ["Email:AppPasswordKey"] = "evrn myba offx fusu",
                ["Email:DisplayName"] = "Getinge Translation Planner"
            })
            .Build();

        _emailService = new EmailService(config);
    }

    [Fact]
    public async Task SendEmailAsync_InvalidEmail_ShouldReturnFalse()
    {
        // Parameters
        string recipient = "not-an-email";
        string title = "Test title";
        string body = "Test body";

        // Run the test
        bool result = await _emailService.SendEmailAsync(
            recipient,
            title,
            body
        );

        // Assert
        result.ShouldBeFalse();
    }

    [Fact]
    public async Task SendEmailAsync_ShouldReturnTrue()
    {
        // Parameters
        string recipient = "totallyValidEmail69@gmail.com";
        string title = "Test title";
        string body = "Test body";

        // Run the test
        bool result = await _emailService.SendEmailAsync(
            recipient,
            title,
            body
        );

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public async Task NotifyTranslationFinished_ShouldReturnTrue()
    {
        // Parameters
        TranslationEmailData EmailTestData = new TranslationEmailData
        {
            Username = "John Test",
            ReceiverEmail = "totallyValidEmail69@gmail.com",
            DocumentName = "John Test Document",
            CrowdinDocumentLink = "www.Crowdin.JohnTestDocument.com",
            TranslationDate = "Saturday, 6 November 6666 at 12:34 CET",
        };

        // Run the test
        bool result = await _emailService.NotifyTranslationFinished(EmailTestData);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public async Task NotifyTranslationScheduled_ShouldReturnTrue()
    {
        // Parameters
        TranslationEmailData EmailTestData = new TranslationEmailData
        {
            Username = "John Test",
            ReceiverEmail = "totallyValidEmail69@gmail.com",
            DocumentName = "John Test Document",
            CrowdinDocumentLink = "www.Crowdin.JohnTestDocument.com",
            TranslationDate = "Saturday, 6 November 6666 at 12:34 CET",
        };

        // Run the test
        bool result = await _emailService.NotifyTranslationScheduled(EmailTestData);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public async Task NotifyNotEnoughTokens_ShouldReturnTrue()
    {
        // Parameters
        TranslationEmailData EmailTestData = new TranslationEmailData
        {
            Username = "John Test",
            ReceiverEmail = "totallyValidEmail69@gmail.com",
            DocumentName = "John Test Document",
            CrowdinDocumentLink = "www.Crowdin.JohnTestDocument.com",
            TranslationDate = "Saturday, 6 November 6666 at 12:34 CET",
        };

        CrowdinTokenEmailData EmailTokenTestData = new CrowdinTokenEmailData
        {
            TokensOwned = 64,
            TokensRequired = 256,
        };

        // Run the test
        bool result = await _emailService.NotifyNotEnoughTokens(EmailTestData, EmailTokenTestData);

        // Assert
        result.ShouldBeTrue();
    }

    [Fact]
    public async Task NotifyGenericError_ShouldReturnTrue()
    {
        // Parameters
        TranslationEmailData EmailTestData = new TranslationEmailData
        {
            Username = "John Test",
            ReceiverEmail = "totallyValidEmail69@gmail.com",
            DocumentName = "John Test Document",
            CrowdinDocumentLink = "www.Crowdin.JohnTestDocument.com",
            TranslationDate = "Saturday, 6 November 6666 at 12:34 CET",
        };

        // Run the test
        bool result = await _emailService.NotifyGenericError(EmailTestData);

        // Assert
        result.ShouldBeTrue();
    }
}