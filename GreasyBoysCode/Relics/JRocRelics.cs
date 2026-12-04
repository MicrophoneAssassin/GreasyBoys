using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using GreasyBoys.GreasyBoysCode.Character;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Relics;

[Pool(typeof(JRocRelicPool))]
public abstract class JRocRelic : GreasyRelic;

/// <summary>Starter relic: runs the Flow chain (alternate Attacks and Skills to build it).</summary>
public sealed class Boombox : JRocRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<FlowPower>()];

    public override Task BeforeCombatStart()
    {
        Flow.ResetChain(Owner.Creature);
        return Task.CompletedTask;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext context, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner) return;
        await Flow.OnCardPlayed(context, Owner.Creature, cardPlay.Card);
    }
}
