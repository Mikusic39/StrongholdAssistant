using ASPAssistant.Core.Models;
using StrongholdAssistant.Host;

namespace StrongholdAssistant.LiveHeadless;

internal static class CanonicalAdapter
{
    public static (MatchState State, ShopContext Context, string[] Missing) ToMatch(CanonicalLiveState input)
    {
        var m = input.Meta;
        var missing = new List<string>();
        var shop = input.Shop;
        var units = input.Units.Select(u => new MatchUnit
        {
            Zone = MatchFact<string?>.Of(u.Zone),
            Col = MatchFact<int?>.Of(u.Col),
            Row = MatchFact<int?>.Of(u.Row),
            Operator = MatchFact<MatchEntity?>.Of(u.CharId is null ? null : new MatchEntity { Id = MatchFact<string?>.Of(u.CharId) }),
            Tier = MatchFact<int?>.Of(u.Tier),
            Elite = MatchFact<bool?>.Of(u.Elite),
            Equipment = MatchFact<MatchEquipment[]?>.Of(u.Equipment?.Select(e => new MatchEquipment
            {
                Id = MatchFact<string?>.Of(e.Id), Elite = MatchFact<bool?>.Of(e.Elite)
            }).ToArray()),
            Dir = MatchFact<string?>.Of(u.Dir),
        }).ToArray();
        var cards = Enumerable.Range(0, 6).Select(i =>
        {
            var c = shop.Slots.FirstOrDefault(x => x.Slot == i);
            return c is null ? new MatchCard() : new MatchCard
            {
                Kind = MatchFact<string?>.Of(c.Kind),
                Card = MatchFact<MatchEntity?>.Of(c.CardId is null ? null : new MatchEntity { Id = MatchFact<string?>.Of(c.CardId) }),
                Tier = MatchFact<int?>.Of(c.Tier),
                Price = MatchFact<int?>.Of(c.Price),
                Bought = MatchFact<bool?>.Of(c.Bought),
            };
        }).ToArray();
        if (input.Targets.MainCovenant is null) missing.Add("targetCovenant");
        if (shop.Slots.Length == 0) missing.Add("shopLayout");
        if (m.RefreshCost is null) missing.Add("refreshCost");
        if (m.UpgradeCost is null) missing.Add("upgradeCost");
        if (m.Round is null || m.Money is null || m.Level is null) missing.Add("economy");
        if (m.Hp is null || m.InitialHp is null) missing.Add("hp/initialHp");
        var state = new MatchState
        {
            GameDataVersion = MatchFact<string?>.Of(m.DataVersion ?? (m.GameVersion is null ? null : $"act3autochess@{m.GameVersion}")),
            ModeId = MatchFact<string?>.Of(m.ModeId), MapId = MatchFact<string?>.Of(m.MapId),
            Round = MatchFact<int?>.Of(m.Round), BossId = MatchFact<string?>.Of(m.BossId),
            StrategyId = MatchFact<string?>.Of(m.StrategyId), Hp = MatchFact<int?>.Of(m.Hp),
            Money = MatchFact<int?>.Of(m.Money), Level = MatchFact<int?>.Of(m.Level),
            UpgradeCost = MatchFact<int?>.Of(m.UpgradeCost), RefreshCost = MatchFact<int?>.Of(m.RefreshCost),
            Frozen = MatchFact<bool?>.Of(m.Frozen), Units = MatchFact<MatchUnit[]?>.Of(units), Shop = cards,
            Enemies = MatchFact<MatchEntity[]?>.Of(m.Enemies.Select(id => new MatchEntity { Id = MatchFact<string?>.Of(id) }).ToArray()),
            Covenants = MatchFact<MatchCovenant[]?>.Of(input.Bonds.Select(b => new MatchCovenant
            {
                Id = MatchFact<string?>.Of(b.ProductId), Incomplete = MatchFact<bool?>.Of(b.Incomplete),
                Level = MatchFact<int?>.Of(b.Level), Layers = MatchFact<int?>.Of(b.Layers), Count = MatchFact<int?>.Of(b.Count),
            }).ToArray()),
        };
        var ctx = new ShopContext(m.InitialHp, input.Targets.MainCovenant, input.Targets.SecondCovenant,
            shop.Actions, shop.Buys, shop.Refreshes, null, shop.Losses, shop.Leaks, shop.EquipmentSlot, shop.RoundActionsComplete);
        return (state, ctx, missing.Distinct().ToArray());
    }
}
