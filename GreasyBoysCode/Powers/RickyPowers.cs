using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GreasyBoys.GreasyBoysCode.Powers;

/// <summary>Ricky's temper. Fills up to <see cref="Heat.Max"/>, then he Freaks Out.</summary>
public sealed class HeatPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>Freaking Out: Ricky's next Attack deals double damage.</summary>
public sealed class FreakOutPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;

    public override decimal ModifyDamageMultiplicative(Creature? target, decimal amount, ValueProp props,
        Creature? dealer, CardModel? cardSource, CardPlay? cardPlay)
    {
        if (dealer != Owner || cardSource == null || cardSource.Type != CardType.Attack || !props.IsPoweredAttack())
            return 1m;
        return 2m;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Card.Type != CardType.Attack || cardPlay.Card.Owner?.Creature != Owner) return;
        await PowerCmd.Remove(this);
    }
}

/// <summary>All Heat changes go through here so hitting the cap always triggers a Freak Out.</summary>
public static class Heat
{
    public const int Max = 10;

    public static int Get(Creature creature) => (int)creature.GetPowerAmount<HeatPower>();
    public static bool IsFreakingOut(Creature creature) => creature.HasPower<FreakOutPower>();

    public static async Task Gain(PlayerChoiceContext ctx, Creature creature, int amount, CardModel? source)
    {
        if (amount <= 0) return;
        var current = Get(creature);
        if (current + amount < Max)
        {
            await PowerCmd.Apply<HeatPower>(ctx, creature, amount, creature, source, false);
            return;
        }
        // Boiled over: empty the Heat and Freak Out.
        if (current > 0)
            await PowerCmd.Apply<HeatPower>(ctx, creature, -current, creature, source, false);
        await FreakOut(ctx, creature, source);
    }

    public static async Task FreakOut(PlayerChoiceContext ctx, Creature creature, CardModel? source)
    {
        if (!IsFreakingOut(creature))
            await PowerCmd.Apply<FreakOutPower>(ctx, creature, 1, creature, source, false);
        var seeingRed = (int)creature.GetPowerAmount<SeeingRedPower>();
        if (seeingRed > 0)
            await PowerCmd.Apply<StrengthPower>(ctx, creature, seeingRed, creature, source, false);
    }

    public static async Task Lose(PlayerChoiceContext ctx, Creature creature, int amount, CardModel? source)
    {
        var change = Math.Min(amount, Get(creature));
        if (change > 0)
            await PowerCmd.Apply<HeatPower>(ctx, creature, -change, creature, source, false);
    }

    /// <summary>Removes all Heat and returns how much there was.</summary>
    public static async Task<int> Dump(PlayerChoiceContext ctx, Creature creature, CardModel? source)
    {
        var had = Get(creature);
        await Lose(ctx, creature, had, source);
        return had;
    }
}

/// <summary>Seeing Red: whenever you Freak Out, gain Strength.</summary>
public sealed class SeeingRedPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>Grudge: whenever an enemy attack damages you, deal damage back to it.</summary>
public sealed class GrudgePower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer == null || dealer == Owner || !props.IsPoweredAttack() || dealer.IsDead) return;
        Flash();
        var hits = Owner.HasPower<NeverBackDownPower>() ? 2 : 1;
        for (var i = 0; i < hits && !dealer.IsDead; i++)
            await CreatureCmd.Damage(choiceContext, dealer, Amount, ValueProp.Unpowered, Owner, null, null);
    }
}

/// <summary>Hot Streak: at the start of your turn, gain Heat.</summary>
public sealed class HotStreakPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        Flash();
        await Heat.Gain(choiceContext, Owner, (int)Amount, null);
    }
}

/// <summary>Thick Skull: whenever you lose HP from one of your own cards, gain Strength.</summary>
public sealed class ThickSkullPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer != Owner || cardSource == null || result.UnblockedDamage <= 0 || Owner.IsDead) return;
        Flash();
        await PowerCmd.Apply<StrengthPower>(choiceContext, Owner, Amount, Owner, null);
    }
}

/// <summary>Revenge Plot: at the start of your turn, gain Grudge.</summary>
public sealed class RevengePlotPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        Flash();
        await PowerCmd.Apply<GrudgePower>(choiceContext, Owner, Amount, Owner, null);
    }
}

/// <summary>Never Back Down: your Grudge hits back twice.</summary>
public sealed class NeverBackDownPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Single;
}

/// <summary>Scar Tissue: whenever you lose HP from one of your own cards, gain Block.</summary>
public sealed class ScarTissuePower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer != Owner || cardSource == null || result.UnblockedDamage <= 0 || Owner.IsDead) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>Hard Living: at the start of your turn, lose HP and gain Heat.</summary>
public sealed class HardLivingPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        Flash();
        await CreatureCmd.Damage(choiceContext, Owner, 1, ValueProp.Unpowered, Owner, null, null);
        await Heat.Gain(choiceContext, Owner, (int)Amount, null);
    }
}

/// <summary>Seething: whenever you gain Heat, a random enemy takes damage.</summary>
public sealed class SeethingPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power is not HeatPower || power.Owner != Owner || amount <= 0 || Owner.IsDead) return;
        var combat = Owner.CombatState;
        var target = combat?.RunState.Rng.CombatTargets.NextItem(combat.HittableEnemies);
        if (target == null) return;
        Flash();
        await CreatureCmd.Damage(choiceContext, target, Amount, ValueProp.Unpowered, Owner, null, null);
    }
}

/// <summary>Rock Bottom: whenever you lose HP from one of your own cards, draw cards.</summary>
public sealed class RockBottomPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer != Owner || cardSource?.Owner == null || result.UnblockedDamage <= 0 || Owner.IsDead) return;
        Flash();
        await CardPileCmd.Draw(choiceContext, Amount, cardSource.Owner);
    }
}

/// <summary>Spite: whenever an enemy deals you unblocked damage, gain Grudge.</summary>
public sealed class SpitePower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (target != Owner || dealer == null || dealer.IsPlayer || result.UnblockedDamage <= 0 || Owner.IsDead) return;
        Flash();
        await PowerCmd.Apply<GrudgePower>(choiceContext, Owner, Amount, Owner, null);
    }
}
