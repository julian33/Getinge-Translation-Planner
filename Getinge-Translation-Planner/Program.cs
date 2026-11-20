using Getinge_Translation_Planner.Components;
using Getinge_Translation_Planner.Data;
using Getinge_Translation_Planner.Services;
using Getinge_Translation_Planner.DataModels;
using Microsoft.EntityFrameworkCore;
using Crowdin.Api;
using Syncfusion.Blazor;
using Syncfusion.Licensing;

var builder = WebApplication.CreateBuilder(args);

// license register for Syncfusion CalenderScheduler
SyncfusionLicenseProvider.RegisterLicense("Ngo9BigBOggjHTQxAR8/V1JBaF1cXGFCfFN0Q35YfkNyc0VHY1ZURXxbQ1ZhSXxVd0RhWX5ddXVRR2JaUkF9XEc=");

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

       builder.Services.AddDbContextFactory<AppDbContext>(o =>
       o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<CurrentUserService>();
builder.Services.AddScoped<RoleService>();
builder.Services.AddScoped<ItemService>();


// Add services to the container.
builder.Services.AddHttpClient<ITranslationSystem, CrowdinTranslationSystem>();
builder.Services.AddSyncfusionBlazor();


builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    return new CrowdinApiClient(new CrowdinCredentials
    {
        AccessToken = config["Crowdin:AccessToken"]!
    });
});

var app = builder.Build();

/* EmailService Example Section
// Sample code for sending a custom email
EmailService emailService = new EmailService(builder.Configuration);
// write email in the targetEmail variable. The current email just routes to itself.
// login information for the email for testing can be found in the appsettings.Development.json
string targetEmail = "noreply.getinge.tp@gmail.com"; 
string title = "Translation Scheduled";
string body = "Your Translation request on document26923 has been successfully scheduled for 10/23/2027 at 10:30!";
await emailService.SendEmailAsync(targetEmail, title, body);

// sample code for using preset emails.
TranslationEmailData EmailData = new TranslationEmailData
{
    Username = "(Example UserName: Bob)",
    ReceiverEmail = "noreply.getinge.tp@gmail.com",
    DocumentName = "(Example DocumentName: The Amazing Document)",
    CrowdinDocumentLink = "(Example CrowdinDocumentLink: www.Crowdin.YourDocument.com)",
    TranslationDate = "(Exmaple TranslationDate: Thursday, 5 November 2026 at 14:30 CET)",
};
await emailService.NotifyTranslationScheduled(EmailData);
await emailService.NotifyTranslationFinished(EmailData);
await emailService.NotifyGenericError(EmailData);

CrowdinTokenEmailData EmailTokenData = new CrowdinTokenEmailData
{
    TokensOwned = 64,
    TokensRequired = 256,
};
await emailService.NotifyNotEnoughTokens(EmailData, EmailTokenData);
*/


// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
