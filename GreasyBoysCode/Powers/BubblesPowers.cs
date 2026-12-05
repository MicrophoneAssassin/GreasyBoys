using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace GreasyBoys.GreasyBoysCode.Powers;

/// <summary>
/// Bubbles' Kitties (max <see cref="Kitties.Max"/>). At the end of his turn each one scratches a
/// random enemy.
/// </summary>
public sealed class KittiesPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side,
        IEnumerable<Creature> participants)
    {
        if (side != Owner.Side || Owner.IsDead) return;
        Flash();
        await Kitties.Scratch(choiceContext, Owner, 1);
    }
}

/// <summary>All Kitty changes and scratches go through here so the cap and Sharp Claws always apply.</summary>
public static class Kitties
{
    public const int Max = 7;
    public const int BaseScratch = 2;

    public static int Get(Creature creature) => (int)creature.GetPowerAmount<KittiesPower>();

    public static int ScratchDamage(Creature creature)
        => BaseScratch + (int)creature.GetPowerAmount<SharpClawsPower>();

    /// <summary>Adopt Kitties, up to the cap. Returns how many actually joined.</summary>
    public static async Task<int> Adopt(PlayerChoiceContext ctx, Creature creature, int amount, CardModel? source)
    {
        var room = Max - Get(creature);
        var adopted = Math.Min(amount, room);
        if (adopted > 0)
            await PowerCmd.Apply<KittiesPower>(ctx, creature, adopted, creature, source, false);
        return adopted;
    }

    /// <summary>Every Kitty scratches a random enemy, <paramref name="rounds"/> times over.</summary>
    public static async Task Scratch(PlayerChoiceContext ctx, Creature creature, int rounds)
    {
        var combat = creature.CombatState;
        if (combat == null) return;
        var damage = ScratchDamage(creature);
        for (var r = 0; r < rounds; r++)
        for (var i = 0; i < Get(creature); i++)
        {
            var target = combat.RunState.Rng.CombatTargets.NextItem(combat.HittableEnemies);
            if (target == null) return;
            await CreatureCmd.Damage(ctx, target, damage, ValueProp.Unpowered, creature, null, null);
        }
    }

    /// <summary>A player on the team took real damage from an enemy.</summary>
    public static bool IsTeammateHurt(Creature target, DamageResult result, Creature? dealer)
        => target.IsPlayer && dealer != null && !dealer.IsPlayer && result.UnblockedDamage > 0;
}

/// <summary>Sharp Claws: Kitties deal extra damage.</summary>
public sealed class SharpClawsPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;
}

/// <summary>Overprotective: whenever you or another player takes unblocked damage from an enemy, your Kitties scratch.</summary>
public sealed class OverprotectivePower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterDamageReceived(PlayerChoiceContext choiceContext, Creature target, DamageResult result,
        ValueProp props, Creature? dealer, CardModel? cardSource)
    {
        if (!Kitties.IsTeammateHurt(target, result, dealer) || Owner.IsDead || Kitties.Get(Owner) == 0) return;
        Flash();
        await Kitties.Scratch(choiceContext, Owner, (int)Amount);
    }
}

/// <summary>Crazy Cat Man: at the start of your turn, adopt Kitties.</summary>
public sealed class CrazyCatManPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        if (await Kitties.Adopt(choiceContext, Owner, (int)Amount, null) > 0) Flash();
    }
}

/// <summary>Neighborhood Watch: at the end of your turn, you and every other player gain Block per Kitty.</summary>
public sealed class NeighborhoodWatchPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, CombatSide side, IEnumerable<Creature> creatures)
    {
        if (side != Owner.Side || Owner.IsDead) return;
        var block = Kitties.Get(Owner) * Amount;
        if (block <= 0) return;
        Flash();
        foreach (var c in Team.All(Owner)) await CreatureCmd.GainBlock(c, block, ValueProp.Unpowered, null);
    }
}

/// <summary>Junkyard King: whenever you play a Shiv, a random enemy takes damage for each Kitty.</summary>
public sealed class JunkyardKingPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature != Owner || cardPlay.Card is not MegaCrit.Sts2.Core.Models.Cards.Shiv) return;
        var damage = Kitties.Get(Owner) * Amount;
        var combat = Owner.CombatState;
        var target = combat?.RunState.Rng.CombatTargets.NextItem(combat.HittableEnemies);
        if (damage <= 0 || target == null) return;
        Flash();
        await CreatureCmd.Damage(context, target, damage, ValueProp.Unpowered, Owner, null, null);
    }
}

/// <summary>Workshop: at the start of your turn, add Shivs to your hand.</summary>
public sealed class WorkshopPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Owner.CombatState is not { } combat) return;
        Flash();
        for (var i = 0; i < Amount; i++)
        {
            var shiv = combat.CreateCard<MegaCrit.Sts2.Core.Models.Cards.Shiv>(player);
            var added = await CardPileCmd.AddGeneratedCardToCombat(shiv, PileType.Hand, player);
            CardCmd.PreviewCardPileAdd(added);
        }
    }
}

/// <summary>Recycling: whenever you play a Shiv, gain Block.</summary>
public sealed class RecyclingPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner?.Creature != Owner || cardPlay.Card is not MegaCrit.Sts2.Core.Models.Cards.Shiv) return;
        Flash();
        await CreatureCmd.GainBlock(Owner, Amount, ValueProp.Unpowered, null);
    }
}

/// <summary>Night Shift: at the start of your turn, your Kitties scratch.</summary>
public sealed class NightShiftPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner || Kitties.Get(Owner) <= 0) return;
        Flash();
        await Kitties.Scratch(choiceContext, Owner, (int)Amount);
    }
}

/// <summary>Scrap Genius: at the start of your turn, add Shivs to your hand.</summary>
public sealed class ScrapGeniusPower : GreasyPower
{
    public override PowerType Type => PowerType.Buff;
    public override PowerStackType StackType => PowerStackType.Counter;

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player.Creature != Owner) return;
        Flash();
        await GreasyBoys.GreasyBoysCode.Cards.BubblesJunk.AddShivs(player, (int)Amount);
    }
}
