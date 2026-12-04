using BaseLib.Utils;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using GreasyBoys.GreasyBoysCode.Character;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Relics;

[Pool(typeof(JRocRelicPool))]
public abstract class JRocRelic : GreasyRelic;

/// <summary>Shared boombox behavior: runs the Flow chain (alternate Attacks and Skills to build it).</summary>
public abstract class BoomboxRelic : JRocRelic
{
    protected virtual int StartFlow => 0;
    protected virtual bool ForgivesFirstBreak => false;
    private bool _breakForgiven;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FlowPower>()];

    public override async Task BeforeCombatStart()
    {
        Flow.ResetChain(Owner.Creature);
        _breakForgiven = false;
        if (StartFlow <= 0) return;
        Flash();
        await Flow.Gain(new ThrowingPlayerChoiceContext(), Owner.Creature, StartFlow, null);
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner) return;
        // Replay plays a card again as separate plays; count the series once so it doesn't break the chain.
        if (!cardPlay.IsFirstInSeries) return;
        var forgiven = await Flow.OnCardPlayed(context, Owner.Creature, cardPlay.Card,
            forgiveBreak: ForgivesFirstBreak && !_breakForgiven);
        if (forgiven)
        {
            _breakForgiven = true;
            Flash();
        }
    }
}

/// <summary>Starter relic: runs the Flow chain (alternate Attacks and Skills to build it).</summary>
public sealed class Boombox : BoomboxRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    public override RelicModel? GetUpgradeReplacement() => ModelDb.Relic<SoundSystem>();
}

/// <summary>Touch of Orobas upgrade: start with 2 Flow, and the first break each combat is ignored.</summary>
public sealed class SoundSystem : BoomboxRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;
    protected override int StartFlow => 2;
    protected override bool ForgivesFirstBreak => true;
}
