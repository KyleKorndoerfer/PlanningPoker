using Microsoft.AspNetCore.Components.Server.Circuits;
using PlanningPoker.Core.Rooms;
using PlanningPoker.Web.Components;
using PlanningPoker.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Tables live in memory, shared by every player's circuit.
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TableService>();
builder.Services.AddHostedService<IdleTableSweeper>();

// One per browser tab: marks that tab's players away as soon as its connection drops.
builder.Services.AddScoped<CircuitPresence>();
builder.Services.AddScoped<CircuitHandler>(sp => sp.GetRequiredService<CircuitPresence>());

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.MapStaticAssets();

// Every page needs to know which player is asking, so issue the player cookie up front.
app.Use(PlayerCookie.EnsureAsync);

app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
