using BaseLib.Utils;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using GreasyBoys.GreasyBoysCode.Character;
using GreasyBoys.GreasyBoysCode.Powers;

namespace GreasyBoys.GreasyBoysCode.Relics;

[Pool(typeof(JulianRelicPool))]
public abstract class JulianRelic : GreasyRelic;

/// <summary>Starter relic: start every combat holding a Drink.</summary>
public sealed class PlasticCup : JulianRelic
{
    public override RelicRarity Rarity => RelicRarity.Starter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<DrinkPower>()];

    public override async Task BeforeCombatStart()
    {
        Flash();
        await Drink.Pour(new ThrowingPlayerChoiceContext(), Owner.Creature, null);
    }
}
