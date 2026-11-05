using Getinge_Translation_Planner.Components;
using Getinge_Translation_Planner.Data;
using Getinge_Translation_Planner.Services;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

       builder.Services.AddDbContextFactory<AppDbContext>(o =>
       o.UseNpgsql(builder.Configuration.GetConnectionString("Default")));

builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<EmailService>();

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
