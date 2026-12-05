using GreasyBoys.GreasyBoysCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.ValueProps;

namespace GreasyBoys.GreasyBoysCode.Relics;

// Batch 10: character relics that can drop in a run (3 per character).

// ---------------------------------------------------------------- Ricky

/// <summary>Start each combat with Grudge.</summary>
public sealed class GrudgeList : RickyRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GrudgePower>()];
    public override async Task BeforeCombatStart()
    {
        Flash();
        await PowerCmd.Apply<GrudgePower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 2, Owner.Creature, null);
    }
}

/// <summary>Whenever you Freak Out, gain Energy.</summary>
public sealed class HotSauce : RickyRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    public override async Task AfterPowerAmountChanged(PlayerChoiceContext choiceContext, PowerModel power, decimal amount,
        Creature? applier, CardModel? cardSource)
    {
        if (power is not FreakOutPower || power.Owner != Owner.Creature || amount <= 0) return;
        Flash();
        await PlayerCmd.GainEnergy(1, Owner);
    }
}

/// <summary>At the start of your turn, if you're below half HP, gain Energy.</summary>
public sealed class RedMist : RickyRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        var me = Owner.Creature;
        if (player != Owner || me.CurrentHp * 2 >= me.MaxHp) return;
        Flash();
        await PlayerCmd.GainEnergy(1, Owner);
    }
}

// ---------------------------------------------------------------- Julian

/// <summary>On your first turn each combat, draw extra cards.</summary>
public sealed class Clipboard : JulianRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    private bool _used;
    public override Task BeforeCombatStart() { _used = false; return Task.CompletedTask; }
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || _used) return;
        _used = true;
        Flash();
        await CardPileCmd.Draw(choiceContext, 2, Owner);
    }
}

/// <summary>At the end of your turn, if you hold your Drink, gain Block.</summary>
public sealed class IceBucket : JulianRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DrinkPower>()];
    public override async Task AfterSideTurnEnd(PlayerChoiceContext choiceContext, MegaCrit.Sts2.Core.Combat.CombatSide side,
        IEnumerable<Creature> participants)
    {
        var me = Owner.Creature;
        if (side != me.Side || me.IsDead || !Drink.Has(me)) return;
        Flash();
        await CreatureCmd.GainBlock(me, 4, ValueProp.Unpowered, null);
    }
}

/// <summary>At the start of each combat, you and every other player gain Strength.</summary>
public sealed class WalkieTalkie : JulianRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    public override async Task BeforeCombatStart()
    {
        Flash();
        foreach (var c in Team.All(Owner.Creature))
            await PowerCmd.Apply<StrengthPower>(new ThrowingPlayerChoiceContext(), c, 1, Owner.Creature, null);
    }
}

// ---------------------------------------------------------------- Bubbles

/// <summary>Start each combat with an extra Kitty.</summary>
public sealed class CatFoodBag : BubblesRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<KittiesPower>()];
    public override async Task BeforeCombatStart()
    {
        Flash();
        await Kitties.Adopt(new ThrowingPlayerChoiceContext(), Owner.Creature, 1, null);
    }
}

/// <summary>Start each combat with Parts on the Go-Kart.</summary>
public sealed class SocketSet : BubblesRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<GoKartPower>()];
    public override async Task BeforeCombatStart()
    {
        Flash();
        await GoKart.AddParts(new ThrowingPlayerChoiceContext(), Owner.Creature, 2, null);
    }
}

/// <summary>Kitties scratch for 1 more damage.</summary>
public sealed class CatCollars : BubblesRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<KittiesPower>()];
    public override async Task BeforeCombatStart()
    {
        Flash();
        await PowerCmd.Apply<SharpClawsPower>(new ThrowingPlayerChoiceContext(), Owner.Creature, 1, Owner.Creature, null);
    }
}

// ---------------------------------------------------------------- J-Roc

/// <summary>Start each combat with Flow.</summary>
public sealed class GoldChain : JRocRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FlowPower>()];
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || _used) return;
        _used = true;
        Flash();
        await Flow.Gain(choiceContext, Owner.Creature, 2, null);
    }
    private bool _used;
    public override Task BeforeCombatStart() { _used = false; return Task.CompletedTask; }
}

/// <summary>At the start of your turn, if you have 3+ Flow, gain Block.</summary>
public sealed class Sunglasses : JRocRelic
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || Flow.Get(Owner.Creature) < 3) return;
        Flash();
        await CreatureCmd.GainBlock(Owner.Creature, 4, ValueProp.Unpowered, null);
    }
}

/// <summary>At the start of your turn, if you have 5+ Flow, gain Energy.</summary>
public sealed class PlatinumPlaque : JRocRelic
{
    public override RelicRarity Rarity => RelicRarity.Rare;
    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || Flow.Get(Owner.Creature) < 5) return;
        Flash();
        await PlayerCmd.GainEnergy(1, Owner);
    }
}
