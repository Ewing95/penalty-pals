using MockPlayFab.CloudScript;
using MockPlayFab.Server.Endpoints;
using MockPlayFab.Server.Infrastructure;
using MockPlayFab.Server.Storage;
using MockPlayFab.Server.TitleData;

var builder = WebApplication.CreateBuilder(args);

// PlayFab responses use PascalCase inside "data".
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.PropertyNamingPolicy = null);

builder.Services.Configure<MockLatencyOptions>(builder.Configuration.GetSection("MockLatency"));
builder.Services.AddSingleton<MockLatency>();
builder.Services.AddSingleton(sp => Db.FromConfiguration(
    sp.GetRequiredService<IConfiguration>(), sp.GetRequiredService<IHostEnvironment>()));
builder.Services.AddSingleton(sp => TitleDataStore.FromConfiguration(
    sp.GetRequiredService<IConfiguration>(), sp.GetRequiredService<IHostEnvironment>()));
builder.Services.AddSingleton<PlayerRepository>();
builder.Services.AddSingleton<UserDataRepository>();
builder.Services.AddSingleton<EconomyRepository>();
builder.Services.AddSingleton<ClaimLedger>();
builder.Services.AddSingleton<IServerApi, ServerApi>();
builder.Services.AddSingleton(new CloudScriptRegistry(CloudScriptRegistry.All()));

var app = builder.Build();

app.Services.GetRequiredService<Db>().Migrate();
var titleData = app.Services.GetRequiredService<TitleDataStore>();
titleData.Load();
app.Logger.LogInformation("Loaded title data keys [{Keys}] from {Path}", string.Join(", ", titleData.All.Keys), titleData.RootPath);

app.UsePlayFabErrors();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));
app.MapClientEndpoints();
app.MapCloudScriptEndpoint();
app.MapContentEndpoints();
app.MapAdminEndpoints();

app.Run();

public partial class Program
{
}
