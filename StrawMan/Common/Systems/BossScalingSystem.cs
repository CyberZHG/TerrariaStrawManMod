using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace StrawMan.Common.Systems;

public class BossScalingSystem : ModSystem
{
    public override void Load()
    {
        On_NPC.ScaleStats += ExcludeDecoysFromScaling;
    }

    public override void Unload()
    {
        On_NPC.ScaleStats -= ExcludeDecoysFromScaling;
    }

    private static void ExcludeDecoysFromScaling(On_NPC.orig_ScaleStats orig, NPC self, int? numPlayers, GameModeData gameModeData, float? strengthOverride)
    {
        List<int> slots = StrawManSystem.Instance.ActiveDecoySlots();
        var previous = new bool[slots.Count];
        for (int i = 0; i < slots.Count; i++)
        {
            previous[i] = Main.player[slots[i]].active;
            Main.player[slots[i]].active = false;
        }
        try
        {
            orig(self, numPlayers, gameModeData, strengthOverride);
        }
        finally
        {
            for (int i = 0; i < slots.Count; i++)
            {
                Main.player[slots[i]].active = previous[i];
            }
        }
    }
}
