using ASPAssistant.Core.Models;
using StrongholdAssistant.Host;

namespace StrongholdAssistant.LiveHeadless;

internal static class CanonicalAdapter
{
    public static (MatchState State, ShopContext Context, string[] Missing) ToMatch(
        CanonicalLiveState input,
        IReadOnlyDictionary<string, string> covenantShipMap)
    {
        var m = input.Meta;
        var ext = input.Context ?? new CanonicalContext();
        var missing = new List<string>();

        var units = input.Units.Board
            .Select((u, i) => ToUnit(u, "board", i))
            .Concat(input.Units.Bench.Select((u, i) => ToUnit(u, "bench", i)))
            .ToArray();

        var slots = ext.ShopSlots is { Length: > 0 }
            ? ext.ShopSlots
            : input.Shop.Select(ToSlotFromCell).ToArray();
        if (slots.Length == 0) missing.Add("shopLayout");
        if (ext.ShopSlots is not { Length: > 0 } && input.Shop.Length < 6) missing.Add("shopSlots");
        var cards = Enumerable.Range(0, 6).Select(i =>
        {
            var c = slots.FirstOrDefault(x => x.Slot == i);
            if (c is null) return new MatchCard();
            return new MatchCard
            {
                Kind = MatchFact<string?>.Of(NormalizeShopKind(c.Kind)),
                Card = MatchFact<MatchEntity?>.Of(c.CardId is null ? null : new MatchEntity { Id = MatchFact<string?>.Of(c.CardId) }),
                Tier = MatchFact<int?>.Of(c.Tier),
                Price = MatchFact<int?>.Of(c.Price),
                Bought = MatchFact<bool?>.Of(c.Bought),
            };
        }).ToArray();

        var main = ext.Targets?.MainCovenant;
        if (main is null) missing.Add("targetCovenant");
        if (ext.RefreshCost is null) missing.Add("refreshCost");
        if (m.Price is null) missing.Add("upgradeCost");
        if (m.Round is null || m.Gold is null || m.Level is null) missing.Add("economy");
        if (m.Hp is null || m.InitialHp is null) missing.Add("hp/initialHp");

        // HostApi.ShopInputs uses R-1 first and keeps missing rounds in place.
        var recent = Enumerable.Range(1, 3).Select(n => input.History.LastOrDefault(h => h.Round == m.Round - n)).ToArray();
        var losses = ext.Losses ?? recent.Select(h => h?.Loss).ToArray();
        var leaks = ext.Leaks ?? recent.Select(h => h?.Leaks).ToArray();

        var state = new MatchState
        {
            GameDataVersion = MatchFact<string?>.Of(m.DataVersion ?? (m.GameVersion is null ? null : $"act3autochess@{m.GameVersion}")),
            ModeId = MatchFact<string?>.Of(m.ModeId),
            MapId = MatchFact<string?>.Of(NormalizeMapId(m.MapId)),
            Round = MatchFact<int?>.Of(m.Round),
            BossId = MatchFact<string?>.Of(m.BossId),
            StrategyId = MatchFact<string?>.Of(m.StrategyId),
            Hp = MatchFact<int?>.Of(m.Hp),
            Money = MatchFact<int?>.Of(m.Gold),
            Level = MatchFact<int?>.Of(m.Level),
            UpgradeCost = MatchFact<int?>.Of(m.Price),
            RefreshCost = MatchFact<int?>.Of(ext.RefreshCost),
            Frozen = MatchFact<bool?>.Of(ext.Frozen),
            Units = MatchFact<MatchUnit[]?>.Of(units),
            Shop = cards,
            Enemies = MatchFact<MatchEntity[]?>.Of((ext.Enemies ?? []).Select(id => new MatchEntity { Id = MatchFact<string?>.Of(id) }).ToArray()),
            Covenants = MatchFact<MatchCovenant[]?>.Of(input.Bonds.Select(b => new MatchCovenant
            {
                Id = MatchFact<string?>.Of(MapCovenantId(b.Id, covenantShipMap)),
                // Below the activation threshold does not imply a disabled covenant.
                Incomplete = MatchFact<bool?>.Of(b.Incomplete),
                Level = MatchFact<int?>.Of(b.Tier),
                Layers = MatchFact<int?>.Of(b.Layers),
                Count = MatchFact<int?>.Of(b.Count),
            }).ToArray()),
        };
        var ctx = new ShopContext(
            m.InitialHp,
            main,
            ext.Targets?.SecondCovenant,
            ext.Actions ?? 0,
            ext.Buys ?? 0,
            ext.Refreshes ?? 0,
            m.DeployCap,
            losses,
            leaks,
            ext.EquipmentSlot,
            ext.RoundActionsComplete ?? false);
        return (state, ctx, missing.Distinct().ToArray());
    }

    private static MatchUnit ToUnit(CanonicalUnit u, string zone, int index)
    {
        var items = u.Items ?? [];
        var elites = u.ItemElites ?? [];
        var equipment = items.Select((id, i) => new MatchEquipment
        {
            Id = MatchFact<string?>.Of(id),
            Elite = MatchFact<bool?>.Of(i < elites.Length ? elites[i] : null),
        }).ToArray();
        var board = zone == "board";
        return new MatchUnit
        {
            Zone = MatchFact<string?>.Of(zone),
            Col = MatchFact<int?>.Of(board ? Math.Max(0, u.X - 2) : index + 1),
            Row = MatchFact<int?>.Of(board ? Math.Max(0, u.Y - 2) : 0),
            Operator = MatchFact<MatchEntity?>.Of(u.CharId is null ? null : new MatchEntity { Id = MatchFact<string?>.Of(u.CharId) }),
            Tier = MatchFact<int?>.Of(null),
            Elite = MatchFact<bool?>.Of(u.Elite),
            Equipment = MatchFact<MatchEquipment[]?>.Of(equipment),
            Dir = MatchFact<string?>.Of(u.Dir switch { 0 => "up", 1 => "right", 2 => "down", 3 => "left", _ => null }),
        };
    }

    private static CanonicalShopSlot ToSlotFromCell(CanonicalShopCell cell) => new()
    {
        Slot = cell.I,
        Kind = cell.Kind switch { "char" => "operator", "item" => "equipment", _ => cell.Kind },
        CardId = cell.Kind == "char" ? cell.Av : null,
        Tier = cell.Tier,
        Price = cell.P,
        Bought = false,
    };

    private static string? NormalizeShopKind(string? kind) => kind switch
    {
        "char" => "operator",
        "item" => "equipment",
        _ => kind,
    };

    private static string? NormalizeMapId(string? mapId)
    {
        if (mapId is null) return null;
        const string prefix = "act3autochess_";
        return mapId.StartsWith(prefix, StringComparison.Ordinal) ? mapId[prefix.Length..] : mapId;
    }

    private static string? MapCovenantId(string? id, IReadOnlyDictionary<string, string> map)
    {
        if (id is null) return null;
        return map.TryGetValue(id, out var productId) ? productId : id;
    }
}
