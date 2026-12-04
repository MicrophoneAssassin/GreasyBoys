using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Combat;
using GreasyBoys.GreasyBoysCode.Cards;
using GreasyBoys.GreasyBoysCode.Relics;

namespace GreasyBoys.GreasyBoysCode.Character;


// ---------------- Ricky ----------------
public class Ricky : GreasyCharacterBase
{
    public override string ArtKey => "ricky";
    public override Color ThemeColor => new("c0392b");
    public override int StartingHp => 75;

    public override IEnumerable<CardModel> StartingDeck => [
        ModelDb.Card<StrikeRicky>(), ModelDb.Card<StrikeRicky>(),
        ModelDb.Card<HotheadStrike>(), ModelDb.Card<HotheadStrike>(),
        ModelDb.Card<DefendRicky>(), ModelDb.Card<DefendRicky>(),
        ModelDb.Card<SquareUp>(), ModelDb.Card<SquareUp>(),
        ModelDb.Card<Haymaker>(), ModelDb.Card<BigPlan>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<CheapLighter>()];
    public override CardPoolModel CardPool => ModelDb.CardPool<RickyCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<RickyRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<RickyPotionPool>();
}

public class RickyCardPool : GreasyCardPoolBase
{
    public override string ArtKey => "ricky";
    public override string Title => "Ricky";
    public override float H => 0.0f;
    public override Color DeckEntryCardColor => new("c0392b");
}
public class RickyRelicPool : GreasyRelicPoolBase { public override string ArtKey => "ricky"; public override Color LabOutlineColor => new("c0392b"); }
public class RickyPotionPool : GreasyPotionPoolBase { public override string ArtKey => "ricky"; public override Color LabOutlineColor => new("c0392b"); }

// ---------------- Julian ----------------
public class Julian : GreasyCharacterBase
{
    public override string ArtKey => "julian";
    public override Color ThemeColor => new("d4a017");
    public override int StartingHp => 80;

    public override IEnumerable<CardModel> StartingDeck => [
        ModelDb.Card<StrikeJulian>(), ModelDb.Card<StrikeJulian>(),
        ModelDb.Card<SteadyStrike>(), ModelDb.Card<SteadyStrike>(),
        ModelDb.Card<DefendJulian>(), ModelDb.Card<DefendJulian>(),
        ModelDb.Card<KeepItLevel>(), ModelDb.Card<KeepItLevel>(),
        ModelDb.Card<ChainWhip>(), ModelDb.Card<PourOne>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<PlasticCup>()];
    public override CardPoolModel CardPool => ModelDb.CardPool<JulianCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<JulianRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<JulianPotionPool>();
}

public class JulianCardPool : GreasyCardPoolBase
{
    public override string ArtKey => "julian";
    public override string Title => "Julian";
    public override float H => 0.12f;
    public override Color DeckEntryCardColor => new("d4a017");
}
public class JulianRelicPool : GreasyRelicPoolBase { public override string ArtKey => "julian"; public override Color LabOutlineColor => new("d4a017"); }
public class JulianPotionPool : GreasyPotionPoolBase { public override string ArtKey => "julian"; public override Color LabOutlineColor => new("d4a017"); }

// ---------------- Bubbles ----------------
public class Bubbles : GreasyCharacterBase
{
    public override string ArtKey => "bubbles";
    public override Color ThemeColor => new("5dade2");
    public override int StartingHp => 70;

    public override IEnumerable<CardModel> StartingDeck => [
        ModelDb.Card<StrikeBubbles>(), ModelDb.Card<StrikeBubbles>(),
        ModelDb.Card<WakeTheKitties>(), ModelDb.Card<WakeTheKitties>(),
        ModelDb.Card<DefendBubbles>(), ModelDb.Card<DefendBubbles>(),
        ModelDb.Card<LitterShield>(), ModelDb.Card<LitterShield>(),
        ModelDb.Card<WrenchWhack>(), ModelDb.Card<HereKitty>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<TheShed>()];
    public override CardPoolModel CardPool => ModelDb.CardPool<BubblesCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<BubblesRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<BubblesPotionPool>();
}

public class BubblesCardPool : GreasyCardPoolBase
{
    public override string ArtKey => "bubbles";
    public override string Title => "Bubbles";
    public override float H => 0.55f;
    public override Color DeckEntryCardColor => new("5dade2");
}
public class BubblesRelicPool : GreasyRelicPoolBase { public override string ArtKey => "bubbles"; public override Color LabOutlineColor => new("5dade2"); }
public class BubblesPotionPool : GreasyPotionPoolBase { public override string ArtKey => "bubbles"; public override Color LabOutlineColor => new("5dade2"); }

// ---------------- J-Roc ----------------
public class JRoc : GreasyCharacterBase
{
    public override string ArtKey => "jroc";
    public override Color ThemeColor => new("8e44ad");
    public override int StartingHp => 68;

    public override IEnumerable<CardModel> StartingDeck => [
        ModelDb.Card<StrikeJRoc>(), ModelDb.Card<StrikeJRoc>(),
        ModelDb.Card<Freestyle>(), ModelDb.Card<Freestyle>(),
        ModelDb.Card<DefendJRoc>(), ModelDb.Card<DefendJRoc>(),
        ModelDb.Card<RestBeat>(), ModelDb.Card<RestBeat>(),
        ModelDb.Card<MicDrop>(), ModelDb.Card<HypeUp>(),
    ];

    public override IReadOnlyList<RelicModel> StartingRelics => [ModelDb.Relic<Boombox>()];
    public override CardPoolModel CardPool => ModelDb.CardPool<JRocCardPool>();
    public override RelicPoolModel RelicPool => ModelDb.RelicPool<JRocRelicPool>();
    public override PotionPoolModel PotionPool => ModelDb.PotionPool<JRocPotionPool>();

    protected override void DecorateVisuals(NCreatureVisuals visuals, Vector2 artSize)
        => FlowMeter.Attach(visuals, artSize);
}

public class JRocCardPool : GreasyCardPoolBase
{
    public override string ArtKey => "jroc";
    public override string Title => "JRoc";
    public override float H => 0.78f;
    public override Color DeckEntryCardColor => new("8e44ad");
}
public class JRocRelicPool : GreasyRelicPoolBase { public override string ArtKey => "jroc"; public override Color LabOutlineColor => new("8e44ad"); }
public class JRocPotionPool : GreasyPotionPoolBase { public override string ArtKey => "jroc"; public override Color LabOutlineColor => new("8e44ad"); }
