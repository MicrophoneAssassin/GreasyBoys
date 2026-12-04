using BaseLib.Abstracts;
using BaseLib.Monsters;
using BaseLib.Utils.NodeFactories;
using Godot;
using GreasyBoys.GreasyBoysCode.Character;
using MegaCrit.Sts2.Core.Entities.Ascension;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Acts;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.MonsterMoves.Intents;
using MegaCrit.Sts2.Core.MonsterMoves.MonsterMoveStateMachine;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Rooms;

namespace GreasyBoys.GreasyBoysCode.Monsters;

/// <summary>
/// Cyrus: a loud, small-time tough guy. Hallway enemy, one of the easy early Act 1 fights.
/// Loops Cheap Shot -> Talks Tough -> Waves It Around.
/// </summary>
public sealed class Cyrus : CustomMonsterModel
{
    public const string ArtKey = "cyrus";

    public override int MinInitialHp => AscensionHelper.GetValueIfAscension(AscensionLevel.ToughEnemies, 42, 38);
    public override int MaxInitialHp => MinInitialHp + 4;

    private static int CheapShotDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 8, 7);
    private static int WaveDamage => AscensionHelper.GetValueIfAscension(AscensionLevel.DeadlyEnemies, 5, 4);

    protected override MonsterMoveStateMachine GenerateMoveStateMachine()
    {
        MoveState cheapShot = new MoveBuilder(this, "CHEAP_SHOT").Attack(CheapShotDamage);
        MoveState talksTough = new MoveBuilder(this, "TALKS_TOUGH")
            .ApplyToSelf<StrengthPower>(2)
            .Block(6);
        MoveState wavesItAround = new MoveBuilder(this, "WAVES_IT_AROUND")
            .Attack(WaveDamage)
            .ApplyToPlayers<WeakPower>(1, isStrongDebuff: false);

        cheapShot.FollowUpState = talksTough;
        talksTough.FollowUpState = wavesItAround;
        wavesItAround.FollowUpState = cheapShot;

        return new MonsterMoveStateMachine([cheapShot, talksTough, wavesItAround], cheapShot);
    }

    // ------------------------------------------------------------------ visuals

    /// <summary>Combat art: images/monsters/cyrus.png, a transparent PNG facing left.</summary>
    public static string ArtPath => $"res://{MainFile.ModId}/images/monsters/{ArtKey}.png";

    public override NCreatureVisuals? CreateCustomVisuals()
    {
        var visuals = NodeFactory<NCreatureVisuals>.CreateFromResource(ArtPath);
        CharacterAnimations.Attach(visuals, facingLeft: true);
        return visuals;
    }

    /// <summary>No scene to preload (visuals are built in code), so only the intent icons.</summary>
    public override IEnumerable<string> AssetPaths
    {
        get
        {
            List<string> paths = [ArtPath];
            foreach (var state in GenerateMoveStateMachine().States.Values)
                if (state is MoveState move)
                    foreach (AbstractIntent intent in move.Intents)
                        paths.AddRange(intent.AssetPaths);
            return paths;
        }
    }
}

/// <summary>Cyrus alone, as a weak (early) Act 1 hallway fight.</summary>
public sealed class CyrusEncounter : CustomEncounterModel
{
    public CyrusEncounter() : base(RoomType.Monster) { }

    public override bool IsWeak => true;

    public override bool IsValidForAct(ActModel act) => act is Overgrowth or Underdocks;

    public override IEnumerable<MonsterModel> AllPossibleMonsters => [ModelDb.Monster<Cyrus>()];

    protected override IReadOnlyList<(MonsterModel, string?)> GenerateMonsters() =>
        [(ModelDb.Monster<Cyrus>().ToMutable(), null)];
}
