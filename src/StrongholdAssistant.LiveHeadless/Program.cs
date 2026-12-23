using System.Text.Json;
using ASPAssistant.Core.Models;
using StrongholdAssistant.Host;
using StrongholdAssistant.LiveHeadless;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.UseUrls("http://127.0.0.1:8765");
var app = builder.Build();
var json = new JsonSerializerOptions(JsonSerializerDefaults.Web);
CanonicalLiveState? lastState = null;
var modelDir = Path.Combine(AppContext.BaseDirectory, "data", "models", "garrison-sp3");
var strategyFile = Path.Combine(AppContext.BaseDirectory, "data", "strategies.json");
var strategies = File.Exists(strategyFile)
    ? JsonDocument.Parse(File.ReadAllText(strategyFile)).RootElement.GetProperty("strategies").Deserialize<Strategy[]>(json) ?? []
    : [];
var shipMapFile = Path.Combine(AppContext.BaseDirectory, "data", "covenant_ship_map.json");
var shipMap = File.Exists(shipMapFile)
    ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(shipMapFile), json) ?? []
    : new Dictionary<string, string>();
using var policy = new ShopPolicy(modelDir, strategies: strategies);

app.MapGet("/health", () => Results.Json(new { status = "ok", service = "StrongholdAssistant.LiveHeadless", model = ShopPolicy.ModelId }));
app.MapPost("/state", (CanonicalLiveState state) =>
{
    lastState = state;
    return Results.Json(new { status = "accepted", modeId = state.Meta.ModeId, round = state.Meta.Round });
});
app.MapPost("/shop-advice", (CanonicalLiveState? state) =>
{
    state ??= lastState;
    if (state is null) return Results.Json(new { status = "unavailable", missingInputs = new[] { "state" } });
    if (state.Meta.ModeId is not string mode || !System.Text.RegularExpressions.Regex.IsMatch(mode, "^mode_single_(?:[1-9]|1[0-9]|20)$"))
        return Results.Json(new { status = "unavailable", missingInputs = new[] { "unsupportedMode" }, reason = "ShopPolicy 仅支持单人规程 1..20" });
    if (state.Meta.GameVersion is not ("V3_1" or "V3_1_1") && state.Meta.DataVersion is not ("act3autochess@V3_1" or "act3autochess@V3_1_1"))
        return Results.Json(new { status = "unavailable", missingInputs = new[] { "unsupportedVersion" }, reason = "ShopPolicy 仅支持 V3_1/V3_1_1" });
    var (match, context, adapterMissing) = CanonicalAdapter.ToMatch(state, shipMap);
    var advice = policy.Predict(1, match, context);
    var missing = adapterMissing.Concat(advice.MissingInputs).Distinct().ToArray();
    return Results.Json(advice with { MissingInputs = missing }, json);
});
app.MapPost("/economy", () => Results.Json(new { status = "unavailable", missingInputs = new[] { "notImplemented" } }));
app.MapPost("/lineup", () => Results.Json(new { status = "unavailable", missingInputs = new[] { "notImplemented" } }));
app.Run();
