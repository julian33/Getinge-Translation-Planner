using Getinge_Translation_Planner.Components;
using Getinge_Translation_Planner.services;
using Crowdin.Api;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddScoped<EmailService>();

// Add services to the container.
builder.Services.AddHttpClient<ITranslationSystem, CrowdinTranslationSystem>();

builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    return new CrowdinApiClient(new CrowdinCredentials
    {
        AccessToken = config["Crowdin:AccessToken"]!
    });
});

var app = builder.Build();


// Sample code for sending an email
/*
EmailService emailService = new EmailService(builder.Configuration);
string targetEmail = ""; // write email here.
string title = "Translation Scheduled";
string body = "Your Translation request on document26923 has been successfully scheduled for 10/23/2027 at 10:30!";
await emailService.SendEmailAsync(targetEmail, title, body);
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
