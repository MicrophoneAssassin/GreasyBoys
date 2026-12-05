using MegaCrit.Sts2.Core.HoverTips;
using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Cards;

// Ricky: Heat builds from Attacks (Cheap Lighter) and getting hit; at 10 he Freaks Out and his
// next Attack deals double damage. Rules live in Powers/RickyPowers.cs.

internal static class RickyCardHelpers
{
    public static Task Hit(GreasyCard card, PlayerChoiceContext ctx, CardPlay play, decimal damage, int hits = 1,
        string vfx = "vfx/vfx_attack_blunt")
        => CommonActions.CardAttack(card, play, play.Target, damage, ValueProp.Move, hits, vfx).Execute(ctx);

    public static int Var(GreasyCard card, string name) => (int)card.DynamicVars[name].BaseValue;
}

/// <summary>Ricky's Attacks glow while he's Freaking Out (the next one deals double).</summary>
public abstract class RickyAttack(int cost, CardRarity rarity, TargetType target)
    : RickyCard(cost, CardType.Attack, rarity, target)
{
    protected override bool ShouldGlowGoldInternal =>
        CombatState != null && Owner?.Creature != null && Heat.IsFreakingOut(Owner.Creature);
}

// ---------------------------------------------------------------- Basic (starting deck)

/// <summary>Deal damage. Gain Heat.</summary>
public class Haymaker() : RickyAttack(1, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Move), new("HeatGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Gain Block. Gain Heat.</summary>
public class BigPlan() : RickyCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("HeatGain", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Ricky's Strike variant: hits harder once he's worked up (enough Heat).</summary>
public class HotheadStrike() : RickyAttack(1, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(6, ValueProp.Move), new("HotDamage", 9), new("HeatNeeded", 5)];
    private bool IsHot => Heat.Get(Owner.Creature) >= RickyCardHelpers.Var(this, "HeatNeeded");
    protected override bool ShouldGlowGoldInternal =>
        base.ShouldGlowGoldInternal || (CombatState != null && Owner?.Creature != null && IsHot);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var dmg = IsHot ? DynamicVars["HotDamage"].BaseValue : DynamicVars.Damage.BaseValue;
        await RickyCardHelpers.Hit(this, ctx, play, dmg, vfx: "vfx/vfx_attack_slash");
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars["HotDamage"].UpgradeValueBy(3);
    }
}

/// <summary>Ricky's Defend variant: Block, and getting ready to fight adds Heat.</summary>
public class SquareUp() : RickyCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new("HeatGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Common

/// <summary>A cheap jab.</summary>
public class Shove() : RickyAttack(0, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Deal damage twice.</summary>
public class FlipOut() : RickyAttack(1, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, 2);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Lose Heat; gain Block for each Heat lost.</summary>
public class CoolDown() : RickyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("HeatLoss", 4), new("PerHeat", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var lost = Math.Min(RickyCardHelpers.Var(this, "HeatLoss"), Heat.Get(Owner.Creature));
        await Heat.Lose(ctx, Owner.Creature, lost, this);
        var block = 4 + lost * RickyCardHelpers.Var(this, "PerHeat");
        await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars["PerHeat"].UpgradeValueBy(1);
}

/// <summary>A big hit that gets Ricky going.</summary>
public class Fistfight() : RickyAttack(2, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(14, ValueProp.Move), new("HeatGain", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

/// <summary>Gain a lot of Heat at the cost of some HP.</summary>
public class WorkedUp() : RickyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("HeatGain", 4), new("HpLoss", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.Damage(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HpLoss"), ValueProp.Unpowered,
            Owner.Creature, this, null);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars["HeatGain"].UpgradeValueBy(2);
}

/// <summary>Apply Vulnerable. Gain Heat.</summary>
public class TrashTalk() : RickyCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<VulnerablePower>(2), new("HeatGain", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target != null)
            await PowerCmd.Apply<VulnerablePower>(ctx, play.Target, DynamicVars.Power<VulnerablePower>().BaseValue,
                Owner.Creature, this);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Power<VulnerablePower>().UpgradeValueBy(1);
}

/// <summary>Kick the door in: hit ALL enemies. Gain Heat.</summary>
public class KickTheDoorIn() : RickyAttack(1, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new("HeatGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_blunt").Execute(ctx);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Gain Block. Draw a card.</summary>
public class SmokeBreak() : RickyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Self-damage path: free hit that costs a little HP.</summary>
public class BottleSmash() : RickyAttack(0, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move), new("HpLoss", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.Damage(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HpLoss"), ValueProp.Unpowered,
            Owner.Creature, this, null);
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Self-damage path: pay HP for Heat and cards.</summary>
public class RoughNight() : RickyCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("HpLoss", 2), new("HeatGain", 2), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.Damage(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HpLoss"), ValueProp.Unpowered,
            Owner.Creature, this, null);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

// ---------------------------------------------------------------- Uncommon

/// <summary>Deal damage to ALL enemies based on Heat.</summary>
public class BlowUp() : RickyAttack(1, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerHeat", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var dmg = Heat.Get(Owner.Creature) * RickyCardHelpers.Var(this, "PerHeat");
        if (dmg > 0) await RickyCardHelpers.Hit(this, ctx, play, dmg);
    }
    protected override void OnUpgrade() => DynamicVars["PerHeat"].UpgradeValueBy(1);
}

/// <summary>Gain Energy now, pay in HP. Exhaust.</summary>
public class BadIdea() : RickyCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2), new("HpLoss", 4)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
        await CreatureCmd.Damage(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HpLoss"), ValueProp.Unpowered,
            Owner.Creature, this, null);
    }
    protected override void OnUpgrade() => DynamicVars["HpLoss"].UpgradeValueBy(-2);
}

/// <summary>Raise Heat to 9: one more push and he snaps. Exhaust.</summary>
public class AboutToSnap() : RickyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(0, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var missing = Heat.Max - 1 - Heat.Get(Owner.Creature);
        if (missing > 0) await Heat.Gain(ctx, Owner.Creature, missing, this);
        if (DynamicVars.Block.BaseValue > 0) await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(7);
}

/// <summary>Power: whenever you Freak Out, gain Strength.</summary>
public class SeeingRed() : RickyCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<SeeingRedPower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<SeeingRedPower>(ctx, Owner.Creature, DynamicVars.Power<SeeingRedPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<SeeingRedPower>().UpgradeValueBy(1);
}

/// <summary>Power: whenever an enemy attack damages you, hit it back.</summary>
public class Grudge() : RickyCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<GrudgePower>(3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<GrudgePower>(ctx, Owner.Creature, DynamicVars.Power<GrudgePower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<GrudgePower>().UpgradeValueBy(2);
}

// ---------------------------------------------------------------- Rare

/// <summary>Dump all Heat into one enormous hit. Exhaust.</summary>
public class TotalMeltdown() : RickyAttack(2, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move), new("PerHeat", 5)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var heat = await Heat.Dump(ctx, Owner.Creature, this);
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue + heat * RickyCardHelpers.Var(this, "PerHeat"));
    }
    protected override void OnUpgrade() => DynamicVars["PerHeat"].UpgradeValueBy(1);
}

/// <summary>Power: at the start of your turn, gain Heat.</summary>
public class HotStreak() : RickyCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<HotStreakPower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<HotStreakPower>(ctx, Owner.Creature, DynamicVars.Power<HotStreakPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<HotStreakPower>().UpgradeValueBy(1);
}

/// <summary>A huge hit, then Freak Out.</summary>
public class TheBigScore() : RickyAttack(3, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(24, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Heat.FreakOut(ctx, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}
// ---------------------------------------------------------------- Batch 2: self-damage path

internal static class RickyHp
{
    public static int Missing(GreasyCard card) => card.Owner?.Creature is { } c ? (int)Math.Max(0, c.MaxHp - c.CurrentHp) : 0;
    public static bool BelowHalf(GreasyCard card) => card.Owner?.Creature is { } c && c.CurrentHp * 2 < c.MaxHp;
    public static Task LoseHp(GreasyCard card, PlayerChoiceContext ctx, int amount)
        => CreatureCmd.Damage(ctx, card.Owner.Creature, amount, ValueProp.Unpowered, card.Owner.Creature, card, null);
}

/// <summary>Lose HP. A big hit.</summary>
public class RecklessSwing() : RickyAttack(1, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(12, ValueProp.Move), new("HpLoss", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyHp.LoseHp(this, ctx, RickyCardHelpers.Var(this, "HpLoss"));
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

/// <summary>Gain Block. Gain Heat.</summary>
public class WalkItOff() : RickyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move), new("HeatGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Lose HP. Hit ALL enemies. Gain Heat.</summary>
public class BarBrawl() : RickyAttack(2, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Move), new("HpLoss", 3), new("HeatGain", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyHp.LoseHp(this, ctx, RickyCardHelpers.Var(this, "HpLoss"));
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_blunt").Execute(ctx);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Power: whenever you lose HP from one of your own cards, gain Strength.</summary>
public class ThickSkull() : RickyCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ThickSkullPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<ThickSkullPower>(ctx, Owner.Creature, DynamicVars.Power<ThickSkullPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Gain Block; double it while below half HP.</summary>
public class LastLegs() : RickyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move)];
    protected override bool ShouldGlowGoldInternal => CombatState != null && RickyHp.BelowHalf(this);
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue * (RickyHp.BelowHalf(this) ? 2 : 1),
            ValueProp.Move, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>A hit that grows with your missing HP.</summary>
public class NothingToLose() : RickyAttack(2, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue + RickyHp.Missing(this) / 2);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

// ---------------------------------------------------------------- Batch 3: Grudge path

/// <summary>Gain Block. Gain Grudge.</summary>
public class ComeAtMe() : RickyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move), new PowerVar<GrudgePower>(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await PowerCmd.Apply<GrudgePower>(ctx, Owner.Creature, DynamicVars.Power<GrudgePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Deal damage equal to your Block.</summary>
public class ShoulderCharge() : RickyAttack(1, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(0, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var block = Owner.Creature.Block;
        if (block > 0) await RickyCardHelpers.Hit(this, ctx, play, block);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Deal damage, plus more for each Grudge.</summary>
public class Payback() : RickyAttack(1, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new("PerGrudge", 2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue
            + (int)Owner.Creature.GetPowerAmount<GrudgePower>() * RickyCardHelpers.Var(this, "PerGrudge"));
    protected override void OnUpgrade() => DynamicVars["PerGrudge"].UpgradeValueBy(1);
}

/// <summary>A lot of Block. Gain Grudge.</summary>
public class BringItOn() : RickyCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(12, ValueProp.Move), new PowerVar<GrudgePower>(2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await PowerCmd.Apply<GrudgePower>(ctx, Owner.Creature, DynamicVars.Power<GrudgePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

/// <summary>Power: at the start of your turn, gain Grudge.</summary>
public class RevengePlot() : RickyCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<RevengePlotPower>(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<RevengePlotPower>(ctx, Owner.Creature, DynamicVars.Power<RevengePlotPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Power: your Grudge hits back twice. Gain Grudge.</summary>
public class NeverBackDown() : RickyCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<GrudgePower>(2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<NeverBackDownPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
        await PowerCmd.Apply<GrudgePower>(ctx, Owner.Creature, DynamicVars.Power<GrudgePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Power<GrudgePower>().UpgradeValueBy(2);
}

// ---------------------------------------------------------------- Batch 4: remaining Commons

/// <summary>Deal damage. Gain Heat.</summary>
public class SuckerPunch() : RickyAttack(1, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move), new("HeatGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Lose HP. Deal damage. Apply Vulnerable.</summary>
public class Headbutt() : RickyAttack(1, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars =>
        [new DamageVar(9, ValueProp.Move), new("HpLoss", 2), new PowerVar<VulnerablePower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyHp.LoseHp(this, ctx, RickyCardHelpers.Var(this, "HpLoss"));
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        if (play.Target != null)
            await PowerCmd.Apply<VulnerablePower>(ctx, play.Target, DynamicVars.Power<VulnerablePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Hit ALL enemies twice.</summary>
public class WildSwings() : RickyAttack(1, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(3, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        for (var i = 0; i < 2; i++)
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).TargetingAllOpponents(CombatState!)
                .WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Lose Heat. Draw cards.</summary>
public class BlowOffSteam() : RickyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("HeatLoss", 2), new CardsVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var lost = Math.Min(RickyCardHelpers.Var(this, "HeatLoss"), Heat.Get(Owner.Creature));
        if (lost > 0) await Heat.Lose(ctx, Owner.Creature, lost, this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>Gain Grudge. Draw a card.</summary>
public class ChipOnShoulder() : RickyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<GrudgePower>(1), new CardsVar(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PowerCmd.Apply<GrudgePower>(ctx, Owner.Creature, DynamicVars.Power<GrudgePower>().BaseValue, Owner.Creature, this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Power<GrudgePower>().UpgradeValueBy(1);
}

/// <summary>Lose HP. Gain Heat and Block.</summary>
public class PunchTheWall() : RickyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new("HpLoss", 2), new("HeatGain", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyHp.LoseHp(this, ctx, RickyCardHelpers.Var(this, "HpLoss"));
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Gain Block, plus more for each Grudge.</summary>
public class HoldAGrudge() : RickyCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("PerGrudge", 1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue
            + (int)Owner.Creature.GetPowerAmount<GrudgePower>() * RickyCardHelpers.Var(this, "PerGrudge"), ValueProp.Move, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Batch 5: Uncommons (1 of 3)

/// <summary>Deal damage; three times while Freaking Out.</summary>
public class LosingIt() : RickyAttack(1, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, Heat.IsFreakingOut(Owner.Creature) ? 3 : 1, "vfx/vfx_attack_slash");
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Hit ALL enemies three times. Gain Heat.</summary>
public class Tantrum() : RickyAttack(2, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move), new("HeatGain", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        for (var i = 0; i < 3; i++)
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).TargetingAllOpponents(CombatState!)
                .WithHitFx("vfx/vfx_attack_blunt").Execute(ctx);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

/// <summary>Power: whenever you lose HP from one of your own cards, gain Block.</summary>
public class ScarTissue() : RickyCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<ScarTissuePower>(3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<ScarTissuePower>(ctx, Owner.Creature, DynamicVars.Power<ScarTissuePower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<ScarTissuePower>().UpgradeValueBy(2);
}

/// <summary>Lose HP. Deal damage twice.</summary>
public class BleedingKnuckles() : RickyAttack(1, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move), new("HpLoss", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyHp.LoseHp(this, ctx, RickyCardHelpers.Var(this, "HpLoss"));
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, 2);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Gain Block, plus more for missing HP.</summary>
public class SecondWind() : RickyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block.BaseValue + RickyHp.Missing(this) / 3, ValueProp.Move, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Free: gain Heat. Exhaust.</summary>
public class Fuming() : RickyCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("HeatGain", 3)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    protected override void OnUpgrade() => DynamicVars["HeatGain"].UpgradeValueBy(2);
}

/// <summary>Deal damage to ALL enemies for each Grudge.</summary>
public class LashOut() : RickyAttack(1, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerGrudge", 2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var dmg = (int)Owner.Creature.GetPowerAmount<GrudgePower>() * RickyCardHelpers.Var(this, "PerGrudge");
        if (dmg > 0)
            await DamageCmd.Attack(dmg).FromCard(this, play).TargetingAllOpponents(CombatState!)
                .WithHitFx("vfx/vfx_attack_slash").Execute(ctx);
    }
    protected override void OnUpgrade() => DynamicVars["PerGrudge"].UpgradeValueBy(1);
}

// ---------------------------------------------------------------- Batch 6: Uncommons (2 of 3)

/// <summary>X: hit ALL enemies X times. Gain X Heat.</summary>
public class Rampage() : RickyAttack(0, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var x = ResolveEnergyXValue();
        for (var i = 0; i < x; i++)
            await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).TargetingAllOpponents(CombatState!)
                .WithHitFx("vfx/vfx_attack_blunt").Execute(ctx);
        if (x > 0) await Heat.Gain(ctx, Owner.Creature, x, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Double your Heat. Exhaust.</summary>
public class BoilingPoint() : RickyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var heat = Heat.Get(Owner.Creature);
        if (heat > 0) await Heat.Gain(ctx, Owner.Creature, heat, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Lose a lot of HP. A huge hit.</summary>
public class AllIn() : RickyAttack(2, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(20, ValueProp.Move), new("HpLoss", 5)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyHp.LoseHp(this, ctx, RickyCardHelpers.Var(this, "HpLoss"));
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}

/// <summary>Power: at the start of your turn, lose 1 HP and gain Heat.</summary>
public class HardLiving() : RickyCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<HardLivingPower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<HardLivingPower>(ctx, Owner.Creature, DynamicVars.Power<HardLivingPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<HardLivingPower>().UpgradeValueBy(1);
}

/// <summary>Gain Block. Gain Grudge. Draw a card.</summary>
public class SquaredOff() : RickyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new PowerVar<GrudgePower>(1), new CardsVar(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await PowerCmd.Apply<GrudgePower>(ctx, Owner.Creature, DynamicVars.Power<GrudgePower>().BaseValue, Owner.Creature, this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Deal damage. Gain Grudge.</summary>
public class GrudgeMatch() : RickyAttack(2, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(12, ValueProp.Move), new PowerVar<GrudgePower>(2)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await PowerCmd.Apply<GrudgePower>(ctx, Owner.Creature, DynamicVars.Power<GrudgePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

/// <summary>Gain Block for each Heat.</summary>
public class HotHands() : RickyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerHeat", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var block = Heat.Get(Owner.Creature) * RickyCardHelpers.Var(this, "PerHeat");
        if (block > 0) await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars["PerHeat"].UpgradeValueBy(1);
}

/// <summary>Gain Block. Apply Weak to ALL enemies.</summary>
public class ToughGuyAct() : RickyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move), new PowerVar<WeakPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        foreach (var e in CombatState!.HittableEnemies.ToList())
            await PowerCmd.Apply<WeakPower>(ctx, e, DynamicVars.Power<WeakPower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Batch 7: Uncommons (3 of 3)

/// <summary>Deal damage. Draw a card. Gain Heat.</summary>
public class KnuckleSandwich() : RickyAttack(1, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Move), new CardsVar(1), new("HeatGain", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Gain Heat. Apply Vulnerable to ALL enemies.</summary>
public class HeatedArgument() : RickyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("HeatGain", 2), new PowerVar<VulnerablePower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
        foreach (var e in CombatState!.HittableEnemies.ToList())
            await PowerCmd.Apply<VulnerablePower>(ctx, e, DynamicVars.Power<VulnerablePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Power<VulnerablePower>().UpgradeValueBy(1);
}

/// <summary>Free: lose HP, hit twice.</summary>
public class BloodyNose() : RickyAttack(0, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move), new("HpLoss", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyHp.LoseHp(this, ctx, RickyCardHelpers.Var(this, "HpLoss"));
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, 2);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Gain Block, plus more for each Grudge.</summary>
public class BadBlood() : RickyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move), new("PerGrudge", 3)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override bool ShouldGlowGoldInternal => Owner?.Creature?.HasPower<GrudgePower>() == true;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature,
            DynamicVars.Block.BaseValue + (int)Owner.Creature.GetPowerAmount<GrudgePower>() * RickyCardHelpers.Var(this, "PerGrudge"),
            ValueProp.Move, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Ethereal. Gain Heat.</summary>
public class SlowBurn() : RickyCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("HeatGain", 4)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => Heat.Gain(ctx, Owner.Creature, RickyCardHelpers.Var(this, "HeatGain"), this);
    protected override void OnUpgrade() => DynamicVars["HeatGain"].UpgradeValueBy(2);
}

/// <summary>Lose HP. Hit ALL enemies.</summary>
public class MadDash() : RickyAttack(1, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move), new("HpLoss", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyHp.LoseHp(this, ctx, RickyCardHelpers.Var(this, "HpLoss"));
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue).FromCard(this, play).TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_blunt").Execute(ctx);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Deal damage, plus more for missing HP.</summary>
public class PainTrain() : RickyAttack(2, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue + RickyHp.Missing(this) / 4);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

// ---------------------------------------------------------------- Batch 8: Rares (1 of 2)

/// <summary>Power: whenever you gain Heat, a random enemy takes damage.</summary>
public class Seething() : RickyCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<SeethingPower>(3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<SeethingPower>(ctx, Owner.Creature, DynamicVars.Power<SeethingPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<SeethingPower>().UpgradeValueBy(2);
}

/// <summary>Power: whenever you lose HP from one of your own cards, draw a card.</summary>
public class RockBottom() : RickyCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<RockBottomPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<RockBottomPower>(ctx, Owner.Creature, DynamicVars.Power<RockBottomPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Hit once for each Heat.</summary>
public class BlindRage() : RickyAttack(2, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move)];
    protected override bool ShouldGlowGoldInternal => Owner?.Creature != null && Heat.Get(Owner.Creature) >= 3;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var hits = Heat.Get(Owner.Creature);
        if (hits > 0) await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, hits);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Gain Block equal to your missing HP. Exhaust.</summary>
public class LastStand() : RickyCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override bool ShouldGlowGoldInternal => RickyHp.BelowHalf(this);
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var block = RickyHp.Missing(this);
        if (block > 0) await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Deal damage, plus more per Grudge. Lose all Grudge.</summary>
public class SettleTheScore() : RickyAttack(1, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new("PerGrudge", 4)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override bool ShouldGlowGoldInternal => Owner?.Creature?.HasPower<GrudgePower>() == true;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var grudge = Owner.Creature.GetPower<GrudgePower>();
        var n = grudge == null ? 0 : (int)grudge.Amount;
        if (grudge != null) await PowerCmd.Remove(grudge);
        await RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue + n * RickyCardHelpers.Var(this, "PerGrudge"));
    }
    protected override void OnUpgrade() => DynamicVars["PerGrudge"].UpgradeValueBy(2);
}

/// <summary>Free: lose HP, gain Energy, draw cards.</summary>
public class Rush() : RickyCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1), new("HpLoss", 3), new CardsVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyHp.LoseHp(this, ctx, RickyCardHelpers.Var(this, "HpLoss"));
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

// ---------------------------------------------------------------- Batch 9: Rares (2 of 2)

/// <summary>Power: whenever an enemy deals you unblocked damage, gain Grudge.</summary>
public class Spite() : RickyCard(1, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<SpitePower>(1)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<SpitePower>(ctx, Owner.Creature, DynamicVars.Power<SpitePower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Lose all Heat. Hit ALL enemies for each Heat lost.</summary>
public class Eruption() : RickyAttack(2, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerHeat", 4)];
    protected override bool ShouldGlowGoldInternal => Owner?.Creature != null && Heat.Get(Owner.Creature) >= 3;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var heat = await Heat.Dump(ctx, Owner.Creature, this);
        if (heat <= 0) return;
        await DamageCmd.Attack(heat * RickyCardHelpers.Var(this, "PerHeat")).FromCard(this, play).TargetingAllOpponents(CombatState!)
            .WithHitFx("vfx/vfx_attack_blunt").Execute(ctx);
    }
    protected override void OnUpgrade() => DynamicVars["PerHeat"].UpgradeValueBy(1);
}

/// <summary>Gain Strength. Lose HP. Exhaust.</summary>
public class Adrenaline() : RickyCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(3), new("HpLoss", 6)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await RickyHp.LoseHp(this, ctx, RickyCardHelpers.Var(this, "HpLoss"));
        await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, DynamicVars.Power<StrengthPower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Power<StrengthPower>().UpgradeValueBy(1);
}

/// <summary>Deal damage 5 times.</summary>
public class Beatdown() : RickyAttack(2, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => RickyCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, 5);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(1);
}

/// <summary>Gain Block. Gain Grudge. Exhaust.</summary>
public class DigIn() : RickyCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(12, ValueProp.Move), new PowerVar<GrudgePower>(3)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await PowerCmd.Apply<GrudgePower>(ctx, Owner.Creature, DynamicVars.Power<GrudgePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

/// <summary>Lose all Heat. Gain Block for each Heat lost.</summary>
public class IcePack() : RickyCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("PerHeat", 4)];
    protected override bool ShouldGlowGoldInternal => Owner?.Creature != null && Heat.Get(Owner.Creature) >= 3;
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var heat = await Heat.Dump(ctx, Owner.Creature, this);
        if (heat > 0) await CreatureCmd.GainBlock(Owner.Creature, heat * RickyCardHelpers.Var(this, "PerHeat"), ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars["PerHeat"].UpgradeValueBy(1);
}
