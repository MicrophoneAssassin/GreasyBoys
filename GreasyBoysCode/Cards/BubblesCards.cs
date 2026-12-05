using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Cards;

// Bubbles: adopts Kitties (max 7). At the end of his turn each Kitty scratches a random enemy for
// 2 damage. The Shed gives him one each combat and another whenever anyone on the team takes
// unblocked damage. Rules live in Powers/BubblesPowers.cs.

internal static class BubblesCardHelpers
{
    public static Task Hit(GreasyCard card, PlayerChoiceContext ctx, CardPlay play, decimal damage, int hits = 1,
        string vfx = "vfx/vfx_attack_blunt")
        => CommonActions.CardAttack(card, play, play.Target, damage, ValueProp.Move, hits, vfx).Execute(ctx);

    public static Task HitAll(GreasyCard card, PlayerChoiceContext ctx, CardPlay play, decimal damage)
        => DamageCmd.Attack(damage).FromCard(card, play).TargetingAllOpponents(card.CombatState!)
            .WithHitFx("vfx/vfx_attack_slash").Execute(ctx);

    public static int Var(GreasyCard card, string name) => (int)card.DynamicVars[name].BaseValue;

    public static int KittyCount(GreasyCard card)
        => card.CombatState != null && card.Owner?.Creature != null ? Kitties.Get(card.Owner.Creature) : 0;
}

/// <summary>A Bubbles card that mentions Kitties: shows their tooltip.</summary>
public abstract class BubblesKittyCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : BubblesCard(cost, type, rarity, target)
{
    protected virtual bool UsesKart => false;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => UsesKart
        ? [HoverTipFactory.FromPower<KittiesPower>(), HoverTipFactory.FromPower<GoKartPower>()]
        : [HoverTipFactory.FromPower<KittiesPower>()];
}

/// <summary>A Bubbles card that mentions the Go-Kart: shows its tooltip.</summary>
public abstract class BubblesKartCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : BubblesCard(cost, type, rarity, target)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GoKartPower>()];
}

// ---------------------------------------------------------------- Basic (starting deck)

/// <summary>Deal damage, plus more for each Kitty.</summary>
public class WrenchWhack() : BubblesKittyCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new("PerKitty", 1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => BubblesCardHelpers.Hit(this, ctx, play,
            DynamicVars.Damage.BaseValue + Kitties.Get(Owner.Creature) * BubblesCardHelpers.Var(this, "PerKitty"));
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Gain Block. Adopt a Kitty.</summary>
public class HereKitty() : BubblesKittyCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new("Kitties", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Bubbles' Strike variant: early on, the racket brings another Kitty running.</summary>
public class WakeTheKitties() : BubblesKittyCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(5, ValueProp.Move), new("Below", 3), new("Kitties", 1)];
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && Owner?.Creature != null && BubblesCardHelpers.KittyCount(this) < BubblesCardHelpers.Var(this, "Below");
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        if (Kitties.Get(Owner.Creature) < BubblesCardHelpers.Var(this, "Below"))
            await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Bubbles' Defend variant: Block that grows with the Kitties.</summary>
public class LitterShield() : BubblesKittyCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(3, ValueProp.Move), new("PerKitty", 1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature,
            DynamicVars.Block.BaseValue + Kitties.Get(Owner.Creature) * BubblesCardHelpers.Var(this, "PerKitty"),
            ValueProp.Move, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Common

/// <summary>Adopt Kitties.</summary>
public class RescueMission() : BubblesKittyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Kitties", 2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    protected override void OnUpgrade() => DynamicVars["Kitties"].UpgradeValueBy(1);
}

/// <summary>Gain Block, plus more for each Kitty.</summary>
public class CatNap() : BubblesKittyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new("PerKitty", 1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature,
            DynamicVars.Block.BaseValue + Kitties.Get(Owner.Creature) * BubblesCardHelpers.Var(this, "PerKitty"),
            ValueProp.Move, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Ram them with a shopping cart. Adopt a Kitty that was riding in it.</summary>
public class CartCrash() : BubblesKittyCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(12, ValueProp.Move), new("Kitties", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

/// <summary>Plain Block.</summary>
public class PatchJob() : BubblesCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>A cheap tap with the wrench.</summary>
public class SpannerTap() : BubblesCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Free: adopt a Kitty and draw a card.</summary>
public class KittyTreats() : BubblesKittyCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Kitties", 1), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars["Kitties"].UpgradeValueBy(1);
}

/// <summary>Fling a hubcap: hit ALL enemies.</summary>
public class HubcapToss() : BubblesCard(1, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => BubblesCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Adopt a Kitty. Draw cards.</summary>
public class FeedingTime() : BubblesKittyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Kitties", 1), new CardsVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars["Kitties"].UpgradeValueBy(1);
}

/// <summary>Junk path seed: free chip damage to ALL enemies.</summary>
public class NutsAndBolts() : BubblesCard(0, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => BubblesCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Team protection path: Block per Kitty for you and every other player.</summary>
public class LookOutBoys() : BubblesKittyCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(2, ValueProp.Move), new("PerKitty", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var me = Owner.Creature;
        var block = DynamicVars.Block.BaseValue + Kitties.Get(me) * BubblesCardHelpers.Var(this, "PerKitty");
        await CreatureCmd.GainBlock(me, block, ValueProp.Move, play);
        var mates = CombatState?.GetTeammatesOf(me).Where(c => c is { IsAlive: true, IsPlayer: true } && c != me).ToList() ?? [];
        foreach (var mate in mates) await CreatureCmd.GainBlock(mate, block, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

// ---------------------------------------------------------------- Uncommon

/// <summary>Power: Kitties deal extra damage.</summary>
public class SharpClaws() : BubblesKittyCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<SharpClawsPower>(1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => PowerCmd.Apply<SharpClawsPower>(ctx, Owner.Creature, DynamicVars.Power<SharpClawsPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<SharpClawsPower>().UpgradeValueBy(1);
}

/// <summary>Power: whenever you or another player takes unblocked damage from an enemy, your Kitties scratch.</summary>
public class Overprotective() : BubblesKittyCard(2, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => PowerCmd.Apply<OverprotectivePower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Deal damage to ALL enemies for each Kitty.</summary>
public class Catfight() : BubblesKittyCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerKitty", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var dmg = Kitties.Get(Owner.Creature) * BubblesCardHelpers.Var(this, "PerKitty");
        if (dmg > 0) await BubblesCardHelpers.HitAll(this, ctx, play, dmg);
    }
    protected override void OnUpgrade() => DynamicVars["PerKitty"].UpgradeValueBy(1);
}

/// <summary>Apply Weak to ALL enemies. Gain Block.</summary>
public class Hiss() : BubblesCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WeakPower>(1), new BlockVar(5, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var enemy in CombatState!.HittableEnemies.ToList())
            await PowerCmd.Apply<WeakPower>(ctx, enemy, DynamicVars.Power<WeakPower>().BaseValue, Owner.Creature, this);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Power<WeakPower>().UpgradeValueBy(1);
        DynamicVars.Block.UpgradeValueBy(3);
    }
}

/// <summary>Your Kitties scratch right now.</summary>
public class SicEm() : BubblesKittyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override bool ShouldGlowGoldInternal => BubblesCardHelpers.KittyCount(this) > 0;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play) => Kitties.Scratch(ctx, Owner.Creature, 1);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

// ---------------------------------------------------------------- Rare

/// <summary>Power: at the start of your turn, adopt a Kitty.</summary>
public class CrazyCatMan() : BubblesKittyCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<CrazyCatManPower>(1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => PowerCmd.Apply<CrazyCatManPower>(ctx, Owner.Creature, DynamicVars.Power<CrazyCatManPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Adopt Kitties until you have 7. Exhaust.</summary>
public class FullHouse() : BubblesKittyCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => Kitties.Adopt(ctx, Owner.Creature, Kitties.Max, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Hit ALL enemies, then the Kitties scratch twice. Exhaust.</summary>
public class Stampede() : BubblesKittyCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Kitties.Scratch(ctx, Owner.Creature, 2);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}
// ---------------------------------------------------------------- Batch 2: team protection path

/// <summary>A lot of Block.</summary>
public class ShedWalls() : BubblesCard(2, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(13, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

/// <summary>Gain Block; with enough Kitties, every other player gains it too.</summary>
public class GuardCat() : BubblesKittyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("KittiesNeeded", 3)];
    private bool Enough => BubblesCardHelpers.KittyCount(this) >= BubblesCardHelpers.Var(this, "KittiesNeeded");
    protected override bool ShouldGlowGoldInternal => Enough;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        if (!Enough) return;
        foreach (var mate in Team.Others(Owner.Creature))
            await CreatureCmd.GainBlock(mate, DynamicVars.Block.BaseValue, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Gain Block now and next turn.</summary>
public class DuctTape() : BubblesCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("NextBlock", 6)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BlockNextTurnPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await PowerCmd.Apply<BlockNextTurnPower>(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "NextBlock"),
            Owner.Creature, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["NextBlock"].UpgradeValueBy(2);
    }
}

/// <summary>Power: at the end of your turn, you and every other player gain Block per Kitty.</summary>
public class NeighborhoodWatch() : BubblesKittyCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<NeighborhoodWatchPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<NeighborhoodWatchPower>(ctx, Owner.Creature, DynamicVars.Power<NeighborhoodWatchPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Gain Block. Your Kitties scratch.</summary>
public class ProtectiveInstincts() : BubblesKittyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Kitties.Scratch(ctx, Owner.Creature, 1);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>You and every other player gain a lot of Block. Adopt Kitties. Exhaust.</summary>
public class HunkerDown() : BubblesKittyCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(14, ValueProp.Move), new("Kitties", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var c in Team.All(Owner.Creature))
            await CreatureCmd.GainBlock(c, DynamicVars.Block.BaseValue, ValueProp.Move, play);
        await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(5);
}

// ---------------------------------------------------------------- Batch 3: junk path (Go-Kart Parts, see GoKart in BubblesPowers)


/// <summary>Add Parts to the Go-Kart.</summary>
public class ScrapMetal() : BubblesKartCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Parts", 2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    protected override void OnUpgrade() => DynamicVars["Parts"].UpgradeValueBy(1);
}

/// <summary>Deal damage. Add Parts to the Go-Kart.</summary>
public class JunkToss() : BubblesKartCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new("Parts", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Gain Block. Add Parts to the Go-Kart.</summary>
public class SpareParts() : BubblesKartCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("Parts", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Free: draw a card, add a Part to the Go-Kart. Exhaust.</summary>
public class Tinker() : BubblesKartCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1), new("Parts", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
        await GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    }
    protected override void OnUpgrade() => DynamicVars["Parts"].UpgradeValueBy(1);
}

/// <summary>Power: at the start of your turn, add Parts to the Go-Kart.</summary>
public class Workshop() : BubblesKartCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WorkshopPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<WorkshopPower>(ctx, Owner.Creature, DynamicVars.Power<WorkshopPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Power: the Go-Kart deals more damage for each Kitty.</summary>
public class JunkyardKing() : BubblesKittyCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override bool UsesKart => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<JunkyardKingPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<JunkyardKingPower>(ctx, Owner.Creature, DynamicVars.Power<JunkyardKingPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

// ---------------------------------------------------------------- Batch 4: remaining Commons

/// <summary>Free: adopt a Kitty. Exhaust.</summary>
public class PsstPsst() : BubblesKittyCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Kitties", 1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    protected override void OnUpgrade() => DynamicVars["Kitties"].UpgradeValueBy(1);
}

/// <summary>Deal damage.</summary>
public class WrenchThrow() : BubblesCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Gain Block per Kitty; every other player gains a little.</summary>
public class FixTheFence() : BubblesKittyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new("PerKitty", 1), new("AllyBlock", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature,
            DynamicVars.Block.BaseValue + Kitties.Get(Owner.Creature) * BubblesCardHelpers.Var(this, "PerKitty"), ValueProp.Move, play);
        foreach (var mate in Team.Others(Owner.Creature))
            await CreatureCmd.GainBlock(mate, BubblesCardHelpers.Var(this, "AllyBlock"), ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Deal damage twice; three times with lots of Kitties.</summary>
public class Pounce() : BubblesKittyCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move), new("KittiesNeeded", 5)];
    private bool Enough => BubblesCardHelpers.KittyCount(this) >= BubblesCardHelpers.Var(this, "KittiesNeeded");
    protected override bool ShouldGlowGoldInternal => Enough;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, Enough ? 3 : 2, "vfx/vfx_attack_slash");
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

/// <summary>Gain Block. Adopt a Kitty.</summary>
public class CardboardBox() : BubblesKittyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("Kitties", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Free: add Parts to the Go-Kart.</summary>
public class PocketJunk() : BubblesKartCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Parts", 1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    protected override void OnUpgrade() => DynamicVars["Parts"].UpgradeValueBy(1);
}

/// <summary>Deal damage. Apply Weak.</summary>
public class RustyNail() : BubblesCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new PowerVar<WeakPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
        if (play.Target != null)
            await PowerCmd.Apply<WeakPower>(ctx, play.Target, DynamicVars.Power<WeakPower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars.Power<WeakPower>().UpgradeValueBy(1);
    }
}

// ---------------------------------------------------------------- Batch 5: Uncommons (1 of 3)

/// <summary>Deal damage. Apply Vulnerable.</summary>
public class Hairball() : BubblesCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move), new PowerVar<VulnerablePower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        if (play.Target != null)
            await PowerCmd.Apply<VulnerablePower>(ctx, play.Target, DynamicVars.Power<VulnerablePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Free: your Kitties scratch. Gain Energy. Exhaust.</summary>
public class Catnip() : BubblesKittyCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1), new("Rounds", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Kitties.Scratch(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Rounds"));
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars["Rounds"].UpgradeValueBy(1);
}

/// <summary>A lot of Block.</summary>
public class HardHat() : BubblesCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(11, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

/// <summary>Hit ALL enemies. Add Parts to the Go-Kart.</summary>
public class ScrapStorm() : BubblesKartCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new("Parts", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
        await GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Adopt Kitties. Exhaust.</summary>
public class FosterHome() : BubblesKittyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Kitties", 3)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    protected override void OnUpgrade() => DynamicVars["Kitties"].UpgradeValueBy(1);
}

/// <summary>You and every other player gain Block.</summary>
public class CatPile() : BubblesCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(9, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var c in Team.All(Owner.Creature)) await CreatureCmd.GainBlock(c, DynamicVars.Block.BaseValue, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Power: whenever the Go-Kart rams, gain Block.</summary>
public class Recycling() : BubblesKartCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<RecyclingPower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<RecyclingPower>(ctx, Owner.Creature, DynamicVars.Power<RecyclingPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<RecyclingPower>().UpgradeValueBy(1);
}

// ---------------------------------------------------------------- Batch 6: Uncommons (2 of 3)

/// <summary>X: adopt X Kitties.</summary>
public class NewLitter() : BubblesKittyCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Bonus", 0)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var n = ResolveEnergyXValue() + BubblesCardHelpers.Var(this, "Bonus");
        if (n > 0) await Kitties.Adopt(ctx, Owner.Creature, n, this);
    }
    protected override void OnUpgrade() => DynamicVars["Bonus"].UpgradeValueBy(1);
}

/// <summary>Add Parts to the Go-Kart.</summary>
public class Toolbox() : BubblesKartCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Parts", 3)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    protected override void OnUpgrade() => DynamicVars["Parts"].UpgradeValueBy(1);
}

/// <summary>You and every other player gain Block, plus more per Kitty.</summary>
public class GroupPatch() : BubblesKittyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new("PerKitty", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var block = DynamicVars.Block.BaseValue + Kitties.Get(Owner.Creature) * BubblesCardHelpers.Var(this, "PerKitty");
        foreach (var c in Team.All(Owner.Creature)) await CreatureCmd.GainBlock(c, block, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

/// <summary>Deal damage. Draw a card.</summary>
public class Snatch() : BubblesCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Hit ALL enemies. Apply Vulnerable to ALL enemies.</summary>
public class Blowtorch() : BubblesCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new PowerVar<VulnerablePower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
        foreach (var e in CombatState!.HittableEnemies.ToList())
            await PowerCmd.Apply<VulnerablePower>(ctx, e, DynamicVars.Power<VulnerablePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Free: draw a card for every 2 Kitties. Exhaust (not when upgraded).</summary>
public class CatDoor() : BubblesKittyCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool ShouldGlowGoldInternal => BubblesCardHelpers.KittyCount(this) >= 2;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var n = Kitties.Get(Owner.Creature) / 2;
        if (n > 0) await CardPileCmd.Draw(ctx, n, Owner);
    }
    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}

/// <summary>Free: a small hit. Add Parts to the Go-Kart.</summary>
public class Screwdriver() : BubblesKartCard(0, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Move), new("Parts", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
        await GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Gain Block. Adopt a Kitty. Add Parts to the Go-Kart.</summary>
public class SupplyRun() : BubblesKittyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override bool UsesKart => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("Kitties", 1), new("Parts", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
        await GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Batch 7: Uncommons (3 of 3)

/// <summary>Gain Block, plus more for each Part on the Go-Kart.</summary>
public class JunkWall() : BubblesKartCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move), new("PerPart", 2)];
    private int Parts() => Owner?.Creature == null ? 0 : GoKart.Get(Owner.Creature);
    protected override bool ShouldGlowGoldInternal => Parts() > 0;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature,
            DynamicVars.Block.BaseValue + Parts() * BubblesCardHelpers.Var(this, "PerPart"), ValueProp.Move, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Free, Ethereal: add Parts to the Go-Kart.</summary>
public class ToolBelt() : BubblesKartCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Parts", 2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    protected override void OnUpgrade() => DynamicVars["Parts"].UpgradeValueBy(1);
}

/// <summary>Your Kitties scratch several times.</summary>
public class KittyFrenzy() : BubblesKittyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("Rounds", 2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => Kitties.Scratch(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Rounds"));
    protected override void OnUpgrade() => DynamicVars["Rounds"].UpgradeValueBy(1);
}

/// <summary>Deal damage, plus more per Kitty.</summary>
public class AlleyCat() : BubblesKittyCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move), new("PerKitty", 2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => BubblesCardHelpers.Hit(this, ctx, play,
            DynamicVars.Damage.BaseValue + Kitties.Get(Owner.Creature) * BubblesCardHelpers.Var(this, "PerKitty"), vfx: "vfx/vfx_attack_slash");
    protected override void OnUpgrade() => DynamicVars["PerKitty"].UpgradeValueBy(1);
}

/// <summary>Gain Block. Draw a card.</summary>
public class TapedGlasses() : BubblesCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>A big hit. Adopt a Kitty.</summary>
public class CartRodeo() : BubblesKittyCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(14, ValueProp.Move), new("Kitties", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

/// <summary>Every other player gains Block. Adopt a Kitty.</summary>
public class SpareRoom() : BubblesKittyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("Kitties", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var others = Team.Others(Owner.Creature);
        foreach (var mate in others.Count > 0 ? others : [Owner.Creature])
            await CreatureCmd.GainBlock(mate, DynamicVars.Block.BaseValue, ValueProp.Move, play);
        await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Batch 8: Rares (1 of 2)

/// <summary>Power: at the start of your turn, your Kitties scratch.</summary>
public class NightShift() : BubblesKittyCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<NightShiftPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<NightShiftPower>(ctx, Owner.Creature, DynamicVars.Power<NightShiftPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Power: at the start of your turn, add Parts to the Go-Kart.</summary>
public class ScrapGenius() : BubblesKartCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ScrapGeniusPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<ScrapGeniusPower>(ctx, Owner.Creature, DynamicVars.Power<ScrapGeniusPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>A huge hit. Add Parts to the Go-Kart.</summary>
public class ScrapCannon() : BubblesKartCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(20, ValueProp.Move), new("Parts", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}

/// <summary>You and every other player gain Block per Kitty. Exhaust.</summary>
public class SafeHouse() : BubblesKittyCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerKitty", 3)];
    protected override bool ShouldGlowGoldInternal => BubblesCardHelpers.KittyCount(this) >= 3;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var block = Kitties.Get(Owner.Creature) * BubblesCardHelpers.Var(this, "PerKitty");
        if (block <= 0) return;
        foreach (var c in Team.All(Owner.Creature)) await CreatureCmd.GainBlock(c, block, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars["PerKitty"].UpgradeValueBy(1);
}

/// <summary>Free: gain Energy, draw cards, adopt a Kitty. Exhaust.</summary>
public class LuckyCat() : BubblesKittyCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1), new CardsVar(2), new("Kitties", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
        await Kitties.Adopt(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Kitties"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>Deal damage. Apply Weak and Vulnerable.</summary>
public class Tomcat() : BubblesCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10, ValueProp.Move), new PowerVar<WeakPower>(1), new PowerVar<VulnerablePower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await BubblesCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
        if (play.Target is not { IsAlive: true } t) return;
        await PowerCmd.Apply<WeakPower>(ctx, t, DynamicVars.Power<WeakPower>().BaseValue, Owner.Creature, this);
        await PowerCmd.Apply<VulnerablePower>(ctx, t, DynamicVars.Power<VulnerablePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

// ---------------------------------------------------------------- Batch 9: Rares (2 of 2)

/// <summary>Power: your Go-Kart deals more damage per Part.</summary>
public class Turbo() : BubblesKartCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<TurboPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<TurboPower>(ctx, Owner.Creature, DynamicVars.Power<TurboPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Fill the Go-Kart with Parts. Exhaust.</summary>
public class FullRebuild() : BubblesKartCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool ShouldGlowGoldInternal => Owner?.Creature != null && GoKart.Get(Owner.Creature) < GoKart.MaxParts;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => GoKart.AddParts(ctx, Owner.Creature, GoKart.MaxParts, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Your Go-Kart rams now.</summary>
public class FloorIt() : BubblesKartCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override bool ShouldGlowGoldInternal => Owner?.Creature != null && GoKart.Get(Owner.Creature) > 0;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => GoKart.Ram(ctx, Owner.Creature, 1);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Hit ALL enemies for each Kitty. Your Kitties scratch.</summary>
public class Catnado() : BubblesKittyCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerKitty", 3)];
    protected override bool ShouldGlowGoldInternal => BubblesCardHelpers.KittyCount(this) >= 3;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var damage = Kitties.Get(Owner.Creature) * BubblesCardHelpers.Var(this, "PerKitty");
        if (damage > 0) await BubblesCardHelpers.HitAll(this, ctx, play, damage);
        await Kitties.Scratch(ctx, Owner.Creature, 1);
    }
    protected override void OnUpgrade() => DynamicVars["PerKitty"].UpgradeValueBy(1);
}

/// <summary>Gain Block. Add Parts. Draw a card.</summary>
public class PitStop() : BubblesKartCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move), new("Parts", 2), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await GoKart.AddParts(ctx, Owner.Creature, BubblesCardHelpers.Var(this, "Parts"), this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Power: at the start of your turn, gain Block for each Kitty.</summary>
public class CatCuddles() : BubblesKittyCard(1, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<CatCuddlesPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<CatCuddlesPower>(ctx, Owner.Creature, DynamicVars.Power<CatCuddlesPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<CatCuddlesPower>().UpgradeValueBy(1);
}
