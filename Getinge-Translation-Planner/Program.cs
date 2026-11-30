using Getinge_Translation_Planner.Components;
using Getinge_Translation_Planner.Data;
using Getinge_Translation_Planner.Services;
using Getinge_Translation_Planner.DataModels;
using Microsoft.EntityFrameworkCore;
using Crowdin.Api;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Getinge_Translation_Planner.Model;


var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

       builder.Services.AddDbContextFactory<AppDbContext>(o =>
       o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<EmailService>();
builder.Services.AddScoped<CurrentUserService>();
builder.Services.AddScoped<RoleService>();
builder.Services.AddScoped<QuotaService>();
builder.Services.AddScoped<ItemService>();
builder.Services.AddScoped<TaskService>();
builder.Services.AddScoped<ITranslationSystem, CrowdinTranslationSystem>();
builder.Services.AddScoped<ITranslationSyncService, TranslationSyncService>();
builder.Services.AddScoped<TranslationOrderService>();
builder.Services.AddHostedService<TranslationSyncWorker>();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(o => {
        o.LoginPath = "/";
        o.ExpireTimeSpan = TimeSpan.FromHours(8);
        o.SlidingExpiration = true;
        o.AccessDeniedPath = "/Home";
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();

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
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapPost("/account/login", async ([FromForm] string username, UserService users, HttpContext ctx) =>
{
    var user = await users.GetUserByNameAsync(username.Trim());
    if (user is null) return Results.Redirect("/?error=invalid");

    var roles = await users.GetRolesForUserAsync(user.UserId);
    if (roles.Count == 0) return Results.Redirect("/?error=noroles");

    var claims = new List<Claim>
    {
        new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
        new(ClaimTypes.Name, user.Name),
    };
    claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r.RoleName)));

    await ctx.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
        new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));

    return Results.Redirect("/Home");

    /*if (roles.Count > 1 || roles.Any(r => r.RoleName == RoleNames.Admin))
        return Results.Redirect("/SelectRole");

    return roles[0].RoleName switch
    {
        RoleNames.Requester   => Results.Redirect("/Home"),
        RoleNames.Coordinator => Results.Redirect("/Coordinator"),
        _                     => Results.Redirect("/?error=unknownrole"),
    };*/
});

app.MapPost("/account/logout", async (HttpContext ctx) =>
{
    await ctx.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    return Results.Redirect("/");
});


app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
