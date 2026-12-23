namespace StrongholdAssistant.Host;

// Pure version compatibility shim used while compiling the existing ShopPolicy in this assembly.
public sealed partial class HostApi
{
    public static System.Text.Json.JsonSerializerOptions JsonOptions { get; } = new(System.Text.Json.JsonSerializerDefaults.Web);
    internal static bool SupportsModelVersion(string? game, string model) =>
        game == model || game == "act3autochess@V3_1_1" && model == "act3autochess@V3_1";
}
