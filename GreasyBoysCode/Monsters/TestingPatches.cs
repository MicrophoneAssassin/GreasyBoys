using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Unlocks;

namespace GreasyBoys.GreasyBoysCode.Monsters;

/// <summary>Switches for in-game testing. Set them all back to false before a release.</summary>
public static class TestingFlags
{
    /// <summary>Makes Cyrus the first hallway fight of Act 1 in every run.</summary>
    public const bool ForceCyrusFirst = true;
}

/// <summary>
/// After an act picks its hallway fights, moves Cyrus to the front of Act 1's list
/// (adding him if the random draw left him out). Only active while TestingFlags.ForceCyrusFirst is on.
/// </summary>
[HarmonyPatch]
static class ForceCyrusFirstPatch
{
    private static readonly FieldInfo RoomsField = AccessTools.Field(typeof(ActModel), "_rooms");

    static MethodBase TargetMethod() =>
        typeof(ActModel).GetMethod("GenerateRooms", AccessTools.all, [typeof(Rng), typeof(UnlockState), typeof(bool)])
        ?? typeof(ActModel).GetMethod("GenerateRooms", AccessTools.all, [typeof(Rng), typeof(UnlockState), typeof(bool), typeof(bool)])!;

    [HarmonyPostfix]
    static void Postfix(ActModel __instance)
    {
#pragma warning disable CS0162 // unreachable when the flag is off
        if (!TestingFlags.ForceCyrusFirst) return;
        if (__instance.Index != 0) return;
        if (RoomsField.GetValue(__instance) is not RoomSet rooms) return;

        var cyrus = ModelDb.Encounter<CyrusEncounter>();
        var list = rooms.normalEncounters;
        list.RemoveAll(e => e.Id.Equals(cyrus.Id));
        list.Insert(0, cyrus);
        MainFile.Logger.Info("Testing: Cyrus forced as the first hallway fight of Act 1.");
#pragma warning restore CS0162
    }
}
