using BaseLib.Extensions;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Cards;

// Julian: holds a Drink (Plastic Cup pours one each combat). While held, Skills give 50% more
// Block and he draws 1 extra card a turn; unblocked enemy damage spills it. Some cards pour a
// fresh one, some down it on purpose for a payoff. Rules live in Powers/JulianPowers.cs.

internal static class JulianCardHelpers
{
    public static Task Hit(GreasyCard card, PlayerChoiceContext ctx, CardPlay play, decimal damage, int hits = 1,
        string vfx = "vfx/vfx_attack_blunt")
        => CommonActions.CardAttack(card, play, play.Target, damage, ValueProp.Move, hits, vfx).Execute(ctx);

    public static Task HitAll(GreasyCard card, PlayerChoiceContext ctx, CardPlay play, decimal damage)
        => DamageCmd.Attack(damage).FromCard(card, play).TargetingAllOpponents(card.CombatState!)
            .WithHitFx("vfx/vfx_attack_slash").Execute(ctx);

    public static int Var(GreasyCard card, string name) => (int)card.DynamicVars[name].BaseValue;

    public static bool HasDrink(GreasyCard card)
        => card.CombatState != null && card.Owner?.Creature != null && Drink.Has(card.Owner.Creature);

    /// <summary>The other living players in this fight.</summary>
    public static IEnumerable<Creature> Teammates(GreasyCard card)
    {
        var me = card.Owner.Creature;
        return card.CombatState?.GetTeammatesOf(me).Where(c => c is { IsAlive: true, IsPlayer: true } && c != me).ToList()
               ?? [];
    }
}

/// <summary>A Julian card that mentions the Drink: shows its tooltip.</summary>
public abstract class JulianDrinkCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : JulianCard(cost, type, rarity, target)
{
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DrinkPower>()];
}

/// <summary>A Drink card whose bonus only works while the Drink is held: glows gold then.</summary>
public abstract class JulianDrinkBonusCard(int cost, CardType type, CardRarity rarity, TargetType target)
    : JulianDrinkCard(cost, type, rarity, target)
{
    protected override bool ShouldGlowGoldInternal => JulianCardHelpers.HasDrink(this);
}

// ---------------------------------------------------------------- Basic (starting deck)

/// <summary>Deal damage; more while holding the Drink.</summary>
public class ChainWhip() : JulianDrinkBonusCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move), new("Bonus", 3)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var dmg = DynamicVars.Damage.BaseValue + (Drink.Has(Owner.Creature) ? JulianCardHelpers.Var(this, "Bonus") : 0);
        return JulianCardHelpers.Hit(this, ctx, play, dmg, vfx: "vfx/vfx_attack_slash");
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["Bonus"].UpgradeValueBy(2);
    }
}

/// <summary>Gain Block. Pour a Drink.</summary>
public class PourOne() : JulianDrinkCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(4, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Drink.Pour(ctx, Owner.Creature, this);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Julian's Strike variant: hits, and gains a little Block while he holds his Drink.</summary>
public class SteadyStrike() : JulianDrinkBonusCard(1, CardType.Attack, CardRarity.Basic, TargetType.AnyEnemy)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Strike];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new BlockVar(3, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
        if (Drink.Has(Owner.Creature)) await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars.Block.UpgradeValueBy(1);
    }
}

/// <summary>Julian's Defend variant: a Defend he can hold onto until he needs it.</summary>
public class KeepItLevel() : JulianCard(1, CardType.Skill, CardRarity.Basic, TargetType.Self)
{
    protected override HashSet<CardTag> CanonicalTags => [CardTag.Defend];
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Common

/// <summary>Gain Block. Draw a card if holding the Drink.</summary>
public class SteadyHand() : JulianDrinkBonusCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        if (Drink.Has(Owner.Creature)) await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Retain. Gain Block.</summary>
public class CoolCustomer() : JulianCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Free: pour a Drink and gain a little Block.</summary>
public class TopUp() : JulianDrinkCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(2, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Drink.Pour(ctx, Owner.Creature, this);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

/// <summary>Swing the chain around: hit ALL enemies.</summary>
public class ChainSweep() : JulianCard(2, CardType.Attack, CardRarity.Common, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(11, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

/// <summary>Deal damage and gain Block.</summary>
public class BodyCheck() : JulianCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new BlockVar(5, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}

/// <summary>Gain Block; every other player gains Block too.</summary>
public class GotYourBack() : JulianCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("AllyBlock", 5)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        foreach (var mate in JulianCardHelpers.Teammates(this))
            await CreatureCmd.GainBlock(mate, JulianCardHelpers.Var(this, "AllyBlock"), ValueProp.Move, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["AllyBlock"].UpgradeValueBy(3);
    }
}

/// <summary>Deal damage. Draw a card if holding the Drink.</summary>
public class Backhand() : JulianDrinkBonusCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        if (Drink.Has(Owner.Creature)) await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Gain a little Block. Draw cards.</summary>
public class BusinessPlan() : JulianCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(3, ValueProp.Move), new CardsVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>Co-op support path: a little Block for you and every other player.</summary>
public class HeadsUp() : JulianCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(3, ValueProp.Move), new("AllyBlock", 3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        foreach (var mate in JulianCardHelpers.Teammates(this))
            await CreatureCmd.GainBlock(mate, JulianCardHelpers.Var(this, "AllyBlock"), ValueProp.Move, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["AllyBlock"].UpgradeValueBy(2);
    }
}

/// <summary>Holding the Drink: gain Energy. Otherwise pour one. Exhaust.</summary>
public class QuickSip() : JulianDrinkBonusCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1), new CardsVar(0)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (Drink.Has(Owner.Creature)) await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
        else await Drink.Pour(ctx, Owner.Creature, this);
        if (DynamicVars.Cards.BaseValue > 0) await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

// ---------------------------------------------------------------- Uncommon

/// <summary>Power: whenever your Drink spills, gain Strength.</summary>
public class MeanDrunk() : JulianDrinkCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MeanDrunkPower>(2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => PowerCmd.Apply<MeanDrunkPower>(ctx, Owner.Creature, DynamicVars.Power<MeanDrunkPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<MeanDrunkPower>().UpgradeValueBy(1);
}

/// <summary>Spill the Drink on purpose: gain Energy and draw. Exhaust.</summary>
public class DownIt() : JulianDrinkBonusCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2), new CardsVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (!await Drink.Spill(ctx, Owner.Creature, this)) return;
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>Deal damage and apply Weak.</summary>
public class ChainLash() : JulianCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move), new PowerVar<WeakPower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
        if (play.Target != null)
            await PowerCmd.Apply<WeakPower>(ctx, play.Target, DynamicVars.Power<WeakPower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
        DynamicVars.Power<WeakPower>().UpgradeValueBy(1);
    }
}

/// <summary>Retain. Gain Block now and again next turn.</summary>
public class PlannedItOut() : JulianCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new("NextBlock", 6)];
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<BlockNextTurnPower>()];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await PowerCmd.Apply<BlockNextTurnPower>(ctx, Owner.Creature, JulianCardHelpers.Var(this, "NextBlock"),
            Owner.Creature, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(2);
        DynamicVars["NextBlock"].UpgradeValueBy(2);
    }
}

/// <summary>Pour a Drink; you and every other player gain Block.</summary>
public class Cheers() : JulianDrinkCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new("AllyBlock", 5)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Drink.Pour(ctx, Owner.Creature, this);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        foreach (var mate in JulianCardHelpers.Teammates(this))
            await CreatureCmd.GainBlock(mate, JulianCardHelpers.Var(this, "AllyBlock"), ValueProp.Move, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["AllyBlock"].UpgradeValueBy(3);
    }
}

// ---------------------------------------------------------------- Rare

/// <summary>Power: at the start of your turn, pour a Drink if you don't have one.</summary>
public class SteadyPour() : JulianDrinkCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => PowerCmd.Apply<SteadyPourPower>(ctx, Owner.Creature, 1, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>A big hit; if holding the Drink, down it and hit twice as hard. Exhaust.</summary>
public class LastCall() : JulianDrinkBonusCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(15, ValueProp.Move), new("Bonus", 15)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var downed = await Drink.Spill(ctx, Owner.Creature, this);
        var dmg = DynamicVars.Damage.BaseValue + (downed ? JulianCardHelpers.Var(this, "Bonus") : 0);
        await JulianCardHelpers.Hit(this, ctx, play, dmg);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(5);
        DynamicVars["Bonus"].UpgradeValueBy(5);
    }
}

/// <summary>Double your Block. Exhaust (not when upgraded).</summary>
public class CoolHead() : JulianCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var block = Owner.Creature.Block;
        // No card play passed: the doubling itself isn't boosted by the Drink or Dexterity.
        if (block > 0) await CreatureCmd.GainBlock(Owner.Creature, block, ValueProp.Unpowered, null);
    }
    protected override void OnUpgrade() => RemoveKeyword(CardKeyword.Exhaust);
}
// ---------------------------------------------------------------- Batch 2: co-op support path

/// <summary>Deal damage; every other player gains Block.</summary>
public class CoverFire() : JulianCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move), new("AllyBlock", 4)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
        foreach (var mate in Team.Others(Owner.Creature))
            await CreatureCmd.GainBlock(mate, JulianCardHelpers.Var(this, "AllyBlock"), ValueProp.Move, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars["AllyBlock"].UpgradeValueBy(2);
    }
}

/// <summary>Apply Weak. Draw a card.</summary>
public class SmoothTalk() : JulianCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WeakPower>(2), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target != null)
            await PowerCmd.Apply<WeakPower>(ctx, play.Target, DynamicVars.Power<WeakPower>().BaseValue, Owner.Creature, this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Power<WeakPower>().UpgradeValueBy(1);
}

/// <summary>You and every other player gain Strength. Exhaust.</summary>
public class TeamMeeting() : JulianCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var c in Team.All(Owner.Creature))
            await PowerCmd.Apply<StrengthPower>(ctx, c, DynamicVars.Power<StrengthPower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Power: at the end of your turn, you and every other player gain Block.</summary>
public class LookoutDuty() : JulianCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<LookoutDutyPower>(3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<LookoutDutyPower>(ctx, Owner.Creature, DynamicVars.Power<LookoutDutyPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<LookoutDutyPower>().UpgradeValueBy(2);
}

/// <summary>Gain Block; holding the Drink, every other player gains it too.</summary>
public class DesignatedDriver() : JulianDrinkBonusCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        if (!Drink.Has(Owner.Creature)) return;
        foreach (var mate in Team.Others(Owner.Creature))
            await CreatureCmd.GainBlock(mate, DynamicVars.Block.BaseValue, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Power: at the start of your turn, you and every other player gain Strength.</summary>
public class RunThePark() : JulianCard(3, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<RunTheParkPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<RunTheParkPower>(ctx, Owner.Creature, DynamicVars.Power<RunTheParkPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

// ---------------------------------------------------------------- Batch 3: plan-ahead path

internal static class JulianHand
{
    public static int Count(GreasyCard card) => card.CombatState == null ? 0 : PileType.Hand.GetPile(card.Owner).Cards.Count;
    public static int RetainCount(GreasyCard card) => card.CombatState == null ? 0
        : PileType.Hand.GetPile(card.Owner).Cards.Count(c => c != card && c.CanonicalKeywords.Contains(CardKeyword.Retain));
}

/// <summary>Retain. Gain Block. Draw a card.</summary>
public class NotesForLater() : JulianCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Retain. Deal damage.</summary>
public class WaitForIt() : JulianCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(9, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, vfx: "vfx/vfx_attack_slash");
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Power: at the start of your turn, gain Block for each card in your hand.</summary>
public class TheLongGame() : JulianCard(1, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<LongGamePower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<LongGamePower>(ctx, Owner.Creature, DynamicVars.Power<LongGamePower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Retain. A lot of Block. Exhaust.</summary>
public class ContingencyPlan() : JulianCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(12, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

/// <summary>Deal damage, plus more for each other Retain card in your hand.</summary>
public class CashIn() : JulianCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new("PerCard", 4)];
    protected override bool ShouldGlowGoldInternal => JulianHand.RetainCount(this) > 0;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.Hit(this, ctx, play,
            DynamicVars.Damage.BaseValue + JulianHand.RetainCount(this) * JulianCardHelpers.Var(this, "PerCard"));
    protected override void OnUpgrade() => DynamicVars["PerCard"].UpgradeValueBy(2);
}

/// <summary>Retain. Gain Energy. Exhaust.</summary>
public class TenStepsAhead() : JulianCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(2), new CardsVar(0)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PlayerCmd.GainEnergy(DynamicVars.Energy.IntValue, Owner);
        if (DynamicVars.Cards.BaseValue > 0) await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(2);
}

// ---------------------------------------------------------------- Batch 4: remaining Commons

/// <summary>Deal damage twice.</summary>
public class DoubleWrap() : JulianCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, 2, "vfx/vfx_attack_slash");
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Pour a Drink. Draw a card.</summary>
public class FreshPour() : JulianDrinkCard(1, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Drink.Pour(ctx, Owner.Creature, this);
        await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>A big hit.</summary>
public class Crowbar() : JulianCard(2, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(16, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(5);
}

/// <summary>Free. Retain. Gain a little Block.</summary>
public class BideTime() : JulianCard(0, CardType.Skill, CardRarity.Common, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(3, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Apply Weak and Vulnerable.</summary>
public class StareDown() : JulianCard(1, CardType.Skill, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WeakPower>(1), new PowerVar<VulnerablePower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target == null) return;
        await PowerCmd.Apply<WeakPower>(ctx, play.Target, DynamicVars.Power<WeakPower>().BaseValue, Owner.Creature, this);
        await PowerCmd.Apply<VulnerablePower>(ctx, play.Target, DynamicVars.Power<VulnerablePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Power<WeakPower>().UpgradeValueBy(1);
        DynamicVars.Power<VulnerablePower>().UpgradeValueBy(1);
    }
}

/// <summary>Free. Retain. A small hit.</summary>
public class QuickJab() : JulianCard(0, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(4, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Deal damage; twice while holding the Drink.</summary>
public class Calculated() : JulianDrinkBonusCard(1, CardType.Attack, CardRarity.Common, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, Drink.Has(Owner.Creature) ? 2 : 1, "vfx/vfx_attack_slash");
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

// ---------------------------------------------------------------- Batch 5: Uncommons (1 of 3)

/// <summary>Pour a Drink. Gain Dexterity. Exhaust.</summary>
public class OnTheRocks() : JulianDrinkCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<DexterityPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Drink.Pour(ctx, Owner.Creature, this);
        await PowerCmd.Apply<DexterityPower>(ctx, Owner.Creature, DynamicVars.Power<DexterityPower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Power<DexterityPower>().UpgradeValueBy(1);
}

/// <summary>Gain Block; draw cards while holding the Drink.</summary>
public class Nightcap() : JulianDrinkBonusCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new CardsVar(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        if (Drink.Has(Owner.Creature)) await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>You and every other player gain Dexterity. Exhaust.</summary>
public class TrainingDay() : JulianCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<DexterityPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var c in Team.All(Owner.Creature))
            await PowerCmd.Apply<DexterityPower>(ctx, c, DynamicVars.Power<DexterityPower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Hit ALL enemies twice.</summary>
public class ChainSpin() : JulianCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        for (var i = 0; i < 2; i++) await JulianCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Free. Retain. Draw cards. Exhaust.</summary>
public class AceInTheHole() : JulianCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(2)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>Retain. Deal damage and gain Block.</summary>
public class MeasuredResponse() : JulianCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(7, ValueProp.Move), new BlockVar(7, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        DynamicVars.Block.UpgradeValueBy(2);
    }
}

/// <summary>Pour a Drink. Every other player gains Block.</summary>
public class RoundOnMe() : JulianDrinkCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new("AllyBlock", 6)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await Drink.Pour(ctx, Owner.Creature, this);
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        foreach (var mate in Team.Others(Owner.Creature))
            await CreatureCmd.GainBlock(mate, JulianCardHelpers.Var(this, "AllyBlock"), ValueProp.Move, play);
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
        DynamicVars["AllyBlock"].UpgradeValueBy(3);
    }
}

// ---------------------------------------------------------------- Batch 6: Uncommons (2 of 3)

/// <summary>X: you and every other player gain Block X times.</summary>
public class OpenBar() : JulianCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override bool HasEnergyCostX => true;
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        var x = ResolveEnergyXValue();
        for (var i = 0; i < x; i++)
            foreach (var c in Team.All(Owner.Creature))
                await CreatureCmd.GainBlock(c, DynamicVars.Block.BaseValue, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

/// <summary>An enemy loses Strength. Exhaust.</summary>
public class Disarm() : JulianCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new("StrengthLoss", 2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (play.Target != null)
            await PowerCmd.Apply<StrengthPower>(ctx, play.Target, -JulianCardHelpers.Var(this, "StrengthLoss"), Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars["StrengthLoss"].UpgradeValueBy(1);
}

/// <summary>Deal damage; apply Vulnerable while holding the Drink.</summary>
public class SteadyAim() : JulianDrinkBonusCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(10, ValueProp.Move), new PowerVar<VulnerablePower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        if (play.Target != null && Drink.Has(Owner.Creature))
            await PowerCmd.Apply<VulnerablePower>(ctx, play.Target, DynamicVars.Power<VulnerablePower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Gain Block. Every other player gains Strength.</summary>
public class BackMeUp() : JulianCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(6, ValueProp.Move), new PowerVar<StrengthPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        foreach (var mate in Team.Others(Owner.Creature))
            await PowerCmd.Apply<StrengthPower>(ctx, mate, DynamicVars.Power<StrengthPower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Power: at the start of your turn, draw a card.</summary>
public class Organized() : JulianCard(2, CardType.Power, CardRarity.Uncommon, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<OrganizedPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<OrganizedPower>(ctx, Owner.Creature, DynamicVars.Power<OrganizedPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Retain. A lot of Block.</summary>
public class HoldTheLine() : JulianCard(2, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(16, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(5);
}

/// <summary>Retain. A big hit.</summary>
public class BigPayoff() : JulianCard(2, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(18, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(6);
}

/// <summary>Gain Block, plus more for each other Retain card in your hand.</summary>
public class Composure() : JulianCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move), new("PerCard", 3)];
    protected override bool ShouldGlowGoldInternal => JulianHand.RetainCount(this) > 0;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature,
            DynamicVars.Block.BaseValue + JulianHand.RetainCount(this) * JulianCardHelpers.Var(this, "PerCard"), ValueProp.Move, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

// ---------------------------------------------------------------- Batch 7: Uncommons (3 of 3)

/// <summary>Retain. Gain Block; draw a card while holding the Drink.</summary>
public class EvenKeel() : JulianDrinkBonusCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(8, ValueProp.Move), new CardsVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
        if (Drink.Has(Owner.Creature)) await CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Hit ALL enemies.</summary>
public class CleanUp() : JulianCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Free, Retain: draw cards.</summary>
public class PocketMoney() : JulianCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    protected override void OnUpgrade() => DynamicVars.Cards.UpgradeValueBy(1);
}

/// <summary>Deal damage. The enemy loses Strength.</summary>
public class FirmHand() : JulianCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(8, ValueProp.Move), new("StrengthLoss", 1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        if (play.Target is { IsAlive: true })
            await PowerCmd.Apply<StrengthPower>(ctx, play.Target, -JulianCardHelpers.Var(this, "StrengthLoss"), Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(3);
}

/// <summary>Free, Ethereal: gain Block.</summary>
public class LastRound() : JulianCard(0, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Ethereal];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(3);
}

/// <summary>Hit twice; three times while holding the Drink.</summary>
public class ShotGlass() : JulianDrinkBonusCard(1, CardType.Attack, CardRarity.Uncommon, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue, Drink.Has(Owner.Creature) ? 3 : 2);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

/// <summary>Retain. You and every other player gain Block.</summary>
public class WatchYourBack() : JulianCard(1, CardType.Skill, CardRarity.Uncommon, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(5, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var c in Team.All(Owner.Creature))
            await CreatureCmd.GainBlock(c, DynamicVars.Block.BaseValue, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(2);
}

// ---------------------------------------------------------------- Batch 8: Rares (1 of 2)

/// <summary>Power: whenever you play a Retain card, draw a card.</summary>
public class Mastermind() : JulianCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MastermindPower>(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<MastermindPower>(ctx, Owner.Creature, DynamicVars.Power<MastermindPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Power: at the start of your turn, you and every other player gain Block.</summary>
public class HeadOfSecurity() : JulianCard(2, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<HeadOfSecurityPower>(4)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<HeadOfSecurityPower>(ctx, Owner.Creature, DynamicVars.Power<HeadOfSecurityPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<HeadOfSecurityPower>().UpgradeValueBy(2);
}

/// <summary>Retain. A huge hit. Exhaust.</summary>
public class Masterstroke() : JulianCard(3, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(30, ValueProp.Move)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(10);
}

/// <summary>Gain Energy. Pour a Drink if you don't have one. Exhaust.</summary>
public class BottomsUp() : JulianCard(0, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await PlayerCmd.GainEnergy(DynamicVars.Energy.BaseValue, Owner);
        if (!Drink.Has(Owner.Creature)) await Drink.Pour(ctx, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Energy.UpgradeValueBy(1);
}

/// <summary>Apply Weak and Vulnerable to ALL enemies. Exhaust.</summary>
public class CallingTheShots() : JulianCard(1, CardType.Skill, CardRarity.Rare, TargetType.AllEnemies)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WeakPower>(2), new PowerVar<VulnerablePower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var e in CombatState!.HittableEnemies.ToList())
        {
            await PowerCmd.Apply<WeakPower>(ctx, e, DynamicVars.Power<WeakPower>().BaseValue, Owner.Creature, this);
            await PowerCmd.Apply<VulnerablePower>(ctx, e, DynamicVars.Power<VulnerablePower>().BaseValue, Owner.Creature, this);
        }
    }
    protected override void OnUpgrade()
    {
        DynamicVars.Power<WeakPower>().UpgradeValueBy(1);
        DynamicVars.Power<VulnerablePower>().UpgradeValueBy(1);
    }
}

/// <summary>Hit ALL enemies 3 times.</summary>
public class ChainReaction() : JulianCard(2, CardType.Attack, CardRarity.Rare, TargetType.AllEnemies)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(5, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        for (var i = 0; i < 3; i++) await JulianCardHelpers.HitAll(this, ctx, play, DynamicVars.Damage.BaseValue);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(2);
}

// ---------------------------------------------------------------- Batch 9: Rares (2 of 2)

/// <summary>Power: at the end of your turn, if you hold your Drink, gain Block.</summary>
public class IronLiver() : JulianDrinkCard(1, CardType.Power, CardRarity.Rare, TargetType.None)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<IronLiverPower>(6)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => await PowerCmd.Apply<IronLiverPower>(ctx, Owner.Creature, DynamicVars.Power<IronLiverPower>().BaseValue, Owner.Creature, this);
    protected override void OnUpgrade() => DynamicVars.Power<IronLiverPower>().UpgradeValueBy(3);
}

/// <summary>Retain. Deal damage. Apply Weak.</summary>
public class FinalWarning() : JulianCard(2, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(12, ValueProp.Move), new PowerVar<WeakPower>(3)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        await JulianCardHelpers.Hit(this, ctx, play, DynamicVars.Damage.BaseValue);
        if (play.Target is { IsAlive: true } t)
            await PowerCmd.Apply<WeakPower>(ctx, t, DynamicVars.Power<WeakPower>().BaseValue, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Damage.UpgradeValueBy(4);
}

/// <summary>Retain. Draw cards. Exhaust.</summary>
public class GrandPlan() : JulianCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(4)];
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => CardPileCmd.Draw(ctx, DynamicVars.Cards.BaseValue, Owner);
    protected override void OnUpgrade() => EnergyCost.UpgradeBy(-1);
}

/// <summary>Deal damage, plus more for each other Retain card in your hand.</summary>
public class CalledIt() : JulianCard(1, CardType.Attack, CardRarity.Rare, TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move), new("PerCard", 6)];
    protected override bool ShouldGlowGoldInternal => JulianHand.RetainCount(this) > 0;
    protected override Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
        => JulianCardHelpers.Hit(this, ctx, play,
            DynamicVars.Damage.BaseValue + JulianHand.RetainCount(this) * JulianCardHelpers.Var(this, "PerCard"));
    protected override void OnUpgrade() => DynamicVars["PerCard"].UpgradeValueBy(2);
}

/// <summary>Retain. You and every other player gain Block. Exhaust.</summary>
public class CircleTheWagons() : JulianCard(2, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Retain, CardKeyword.Exhaust];
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(10, ValueProp.Move)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        foreach (var c in Team.All(Owner.Creature))
            await CreatureCmd.GainBlock(c, DynamicVars.Block.BaseValue, ValueProp.Move, play);
    }
    protected override void OnUpgrade() => DynamicVars.Block.UpgradeValueBy(4);
}

/// <summary>Down your Drink for Strength; if you have none, pour one.</summary>
public class LiquidCourage() : JulianDrinkCard(1, CardType.Skill, CardRarity.Rare, TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<StrengthPower>(2)];
    protected override async Task OnPlay(PlayerChoiceContext ctx, CardPlay play)
    {
        if (await Drink.Spill(ctx, Owner.Creature, this))
            await PowerCmd.Apply<StrengthPower>(ctx, Owner.Creature, DynamicVars.Power<StrengthPower>().BaseValue, Owner.Creature, this);
        else
            await Drink.Pour(ctx, Owner.Creature, this);
    }
    protected override void OnUpgrade() => DynamicVars.Power<StrengthPower>().UpgradeValueBy(1);
}
