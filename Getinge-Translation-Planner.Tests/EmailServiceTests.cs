using Microsoft.Extensions.Configuration;
using Shouldly;
using Xunit;
using Getinge_Translation_Planner.Services;
using Getinge_Translation_Planner.DataModels;

public class EmailServiceTests
{
    private readonly EmailService _emailService;

    public EmailServiceTests()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Email:Address"] = "test@gmail.com",
                ["Email:AppPasswordKey"] = "fake-password",
                ["Email:DisplayName"] = "Test Service"
            })
            .Build();

        _emailService = new EmailService(config);
    }

    [Fact]
    public async Task SendEmailAsync_InvalidEmail_ShouldReturnFalse()
    {
        // Arrange
        string recipient = "not-an-email";
        string title = "Test title";
        string body = "Test body";

        // Act
        bool result = await _emailService.SendEmailAsync(
            recipient,
            title,
            body
        );

        // Assert
        result.ShouldBeFalse();
    }
}