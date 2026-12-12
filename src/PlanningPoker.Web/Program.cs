using Microsoft.AspNetCore.Components.Server.Circuits;
using PlanningPoker.Core.Rooms;
using PlanningPoker.Web.Components;
using PlanningPoker.Web.Services;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

// Errors, logs and traces go to Application Insights when a connection string is set.
builder.AddTelemetry();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Avatar packs from wwwroot/avatars/packs.json; a broken manifest stops the app here.
builder.AddAvatarCatalog();

// Tables live in memory, shared by every player's circuit.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TableService>();
builder.Services.AddHostedService<IdleTableSweeper>();

// One per browser tab: marks that tab's players away as soon as its connection drops.
builder.Services.AddScoped<CircuitPresence>();
builder.Services.AddScoped<CircuitHandler>(sp => sp.GetRequiredService<CircuitPresence>());

// One per browser tab: the avatar this player last picked, to preselect it next time.
builder.Services.AddScoped<AvatarMemory>();

// App Service pings this to check the app is alive (see docs/deploy-azure.md).
builder.Services.AddHealthChecks();

WebApplication app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // Tells browsers to use HTTPS only for this site (30 days by default).
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.Use(SecurityHeaders.AddAsync);

app.MapStaticAssets();
app.MapHealthChecks("/healthz");

// Every page needs to know which player is asking, so issue the player cookie up front
// (but not to App Service's health probe).
app.UseWhen(
    context => !context.Request.Path.StartsWithSegments("/healthz"),
    branch => branch.Use(PlayerCookie.EnsureAsync));

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
