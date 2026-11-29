using System;
using Terraria;
using Terraria.ModLoader;

namespace StrawMan.Common.Systems;

// The dedicated-server network thread runs Netplay.UpdateConnectedClients continuously and forces
// every player slot without a live connection to active=false. The decoy occupies such a slot, so
// it was being flipped inactive thousands of times a second, racing the game thread and making
// bosses (incl. Calamity's) briefly see "no living players" and despawn. We detour that sweep and
// mark decoy slots PendingTermination for the duration of the call, so it takes its first early-out
// (continue) and never touches their active flag. The decoy's active state is therefore never
// written false by the network thread - no race.
public class DecoySlotKeepAlive : ModSystem
{
    private static Action<RemoteClient, bool> setPendingTermination;

    public override void Load()
    {
        var setter = typeof(RemoteClient).GetProperty("PendingTermination").GetSetMethod(nonPublic: true);
        setPendingTermination = (Action<RemoteClient, bool>)Delegate.CreateDelegate(typeof(Action<RemoteClient, bool>), setter);
        On_Netplay.UpdateConnectedClients += ProtectDecoySlots;
    }

    public override void Unload()
    {
        On_Netplay.UpdateConnectedClients -= ProtectDecoySlots;
        setPendingTermination = null;
    }

    private static void ProtectDecoySlots(On_Netplay.orig_UpdateConnectedClients orig)
    {
        int[] slots = StrawManSystem.DecoySlotSnapshot;
        if (slots.Length == 0)
        {
            orig();
            return;
        }

        var saved = new bool[slots.Length];
        for (int i = 0; i < slots.Length; i++)
        {
            RemoteClient c = Netplay.Clients[slots[i]];
            if (c == null)
            {
                continue;
            }
            saved[i] = c.PendingTermination;
            setPendingTermination(c, true);
        }
        try
        {
            orig();
        }
        finally
        {
            for (int i = 0; i < slots.Length; i++)
            {
                RemoteClient c = Netplay.Clients[slots[i]];
                if (c != null)
                {
                    setPendingTermination(c, saved[i]);
                }
            }
        }
    }
}
