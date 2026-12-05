using MegaCrit.Sts2.Core.Entities.Creatures;

namespace GreasyBoys.GreasyBoysCode;

/// <summary>Co-op helpers: "you and every other player" effects.</summary>
public static class Team
{
    /// <summary>Every living player in this fight, including <paramref name="me"/>.</summary>
    public static List<Creature> All(Creature me)
    {
        var list = me.CombatState?.GetTeammatesOf(me).Where(c => c is { IsAlive: true, IsPlayer: true }).ToList() ?? [];
        if (!list.Contains(me) && me.IsAlive) list.Insert(0, me);
        return list;
    }

    /// <summary>Every other living player in this fight.</summary>
    public static List<Creature> Others(Creature me) => All(me).Where(c => c != me).ToList();
}
