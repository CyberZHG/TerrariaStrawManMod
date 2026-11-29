using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using StrawMan.Common.Config;
using StrawMan.Common.Players;

namespace StrawMan.Common.Systems;

public class StrawManSystem : ModSystem
{
    public const byte MsgToggleRequest = 1;   // client -> server: toggle the straw man at origin
    public const byte MsgSetState = 2;        // server -> clients: straw man at origin is (de)activated
    public const byte MsgRequestFullSync = 3; // client -> server: resend every active straw man

    private const int DecoyLife = 100000;
    private const int DamageTextCooldown = 5;

    private readonly Dictionary<Point16, int> decoys = new();
    private readonly Dictionary<int, Player> decoyPlayers = new();
    private readonly Dictionary<Point16, int> damageTextCooldowns = new();

    // Published snapshot of active decoy slots, safe to read from the server network thread.
    private static volatile int[] decoySlotSnapshot = System.Array.Empty<int>();
    public static int[] DecoySlotSnapshot => decoySlotSnapshot;

    public static StrawManSystem Instance => ModContent.GetInstance<StrawManSystem>();

    public bool IsActivated(Point16 origin) => decoys.ContainsKey(origin);

    public void RequestToggle(Point16 origin)
    {
        if (Main.netMode == NetmodeID.SinglePlayer)
        {
            ToggleAuthoritative(origin);
        }
        else if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            ModPacket packet = Mod.GetPacket();
            packet.Write(MsgToggleRequest);
            packet.Write(origin.X);
            packet.Write(origin.Y);
            packet.Send();
        }
    }

    public void EnsureDeactivated(Point16 origin)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            return;
        }
        if (decoys.ContainsKey(origin))
        {
            DeactivateAuthoritative(origin);
            BroadcastState(origin);
        }
    }

    public void HandleToggleRequest(Point16 origin) => ToggleAuthoritative(origin);

    public void HandleSetState(Point16 origin, bool activated, int slot)
    {
        if (activated)
        {
            if (decoys.ContainsKey(origin))
            {
                return;
            }
            if (slot >= 0 && slot < Main.maxPlayers)
            {
                InstallDecoy(slot, AnchorPosition(origin));
                decoys[origin] = slot;
            }
            else
            {
                decoys[origin] = -1;
            }
        }
        else
        {
            if (decoys.TryGetValue(origin, out int existing))
            {
                ClearSlot(existing); // no-op for -1
                decoys.Remove(origin);
            }
            damageTextCooldowns.Remove(origin);
        }
        RefreshSnapshot();
    }

    public void HandleFullSyncRequest(int toClient)
    {
        foreach (Point16 origin in decoys.Keys)
        {
            BroadcastState(origin, toClient);
        }
    }

    public void SendFullSyncRequest()
    {
        if (Main.netMode != NetmodeID.MultiplayerClient)
        {
            return;
        }
        ModPacket packet = Mod.GetPacket();
        packet.Write(MsgRequestFullSync);
        packet.Send();
    }

    private void ToggleAuthoritative(Point16 origin)
    {
        if (decoys.ContainsKey(origin))
        {
            DeactivateAuthoritative(origin);
        }
        else
        {
            ActivateAuthoritative(origin);
        }
        BroadcastState(origin);
    }

    private bool ActivateAuthoritative(Point16 origin)
    {
        if (decoys.ContainsKey(origin))
        {
            return true;
        }

        int slot = FindFreeSlot();
        if (slot < 0)
        {
            return false;
        }

        InstallDecoy(slot, AnchorPosition(origin));
        decoys[origin] = slot;
        RefreshSnapshot();
        return true;
    }

    private void InstallDecoy(int slot, Vector2 anchor)
    {
        Player p = new Player { whoAmI = slot };
        p.name = "";
        p.width = 20;
        p.height = 42;
        p.position = anchor;
        p.direction = 1;
        p.difficulty = 0;
        p.statLifeMax = p.statLifeMax2 = DecoyLife;
        p.statLife = DecoyLife;
        p.statManaMax = p.statManaMax2 = 20;
        p.statMana = 20;
        p.dead = false;
        p.immune = false;

        StrawManDummyPlayer dummy = p.GetModPlayer<StrawManDummyPlayer>();
        dummy.IsDecoy = true;
        dummy.Anchor = anchor;

        p.active = false;
        Main.player[slot] = p;
        decoyPlayers[slot] = p;
    }

    private void DeactivateAuthoritative(Point16 origin)
    {
        if (decoys.TryGetValue(origin, out int slot))
        {
            ClearSlot(slot);
            decoys.Remove(origin);
            damageTextCooldowns.Remove(origin);
            RefreshSnapshot();
        }
    }

    private void BroadcastState(Point16 origin, int toClient = -1)
    {
        if (Main.netMode != NetmodeID.Server)
        {
            return;
        }
        bool activated = IsActivated(origin);
        ModPacket packet = Mod.GetPacket();
        packet.Write(MsgSetState);
        packet.Write(origin.X);
        packet.Write(origin.Y);
        packet.Write(activated);
        if (activated)
        {
            packet.Write(decoys[origin]);
        }
        packet.Send(toClient);
    }

    public override void PreUpdateNPCs()
    {
        int aggro = StrawManConfig.Aggro;
        foreach (int slot in decoys.Values)
        {
            if (slot < 0 || slot >= Main.maxPlayers || !decoyPlayers.TryGetValue(slot, out Player p))
            {
                continue;
            }

            Main.player[slot] = p;
            p.active = true;
            p.dead = false;
            p.ghost = false;
            p.position = p.GetModPlayer<StrawManDummyPlayer>().Anchor;
            p.velocity = Vector2.Zero;
            p.statLife = p.statLifeMax2;
            p.breath = p.breathMax;
            p.gravDir = 1f;
            p.name = "";
            p.aggro = aggro;
        }
    }

    // On the server the decoy stays active full-time so boss despawn checks always count it as a living player.
    // Clients/single-player hide it again outside the NPC phase so it never renders or shows on hover.
    public override void PostUpdateNPCs()
    {
        if (Main.netMode == NetmodeID.Server)
        {
            return;
        }
        foreach (int slot in decoys.Values)
        {
            if (slot >= 0 && slot < Main.maxPlayers && decoyPlayers.ContainsKey(slot))
            {
                Main.player[slot].active = false;
            }
        }
    }

    public override void PostUpdatePlayers()
    {
        if (!Main.dedServ)
        {
            ShowDamageNumbers();
        }
    }

    private void ShowDamageNumbers()
    {
        foreach (var pair in decoys)
        {
            Point16 origin = pair.Key;

            if (damageTextCooldowns.TryGetValue(origin, out int cd) && cd > 0)
            {
                damageTextCooldowns[origin] = cd - 1;
                continue;
            }

            Rectangle box = DecoyHitbox(origin);
            int damage = IncomingContactDamage(box);
            if (damage > 0)
            {
                CombatText.NewText(box, new Color(255, 80, 80), damage);
                damageTextCooldowns[origin] = DamageTextCooldown;
            }
        }
    }

    private static int IncomingContactDamage(Rectangle box)
    {
        int best = 0;
        for (int i = 0; i < Main.maxNPCs; i++)
        {
            NPC npc = Main.npc[i];
            if (!npc.active || npc.friendly || npc.damage <= 0)
            {
                continue;
            }
            if (npc.Hitbox.Intersects(box) && npc.damage > best)
            {
                best = npc.damage;
            }
        }
        for (int i = 0; i < Main.maxProjectiles; i++)
        {
            Projectile proj = Main.projectile[i];
            if (!proj.active || !proj.hostile || proj.damage <= 0)
            {
                continue;
            }
            if (proj.Hitbox.Intersects(box) && proj.damage > best)
            {
                best = proj.damage;
            }
        }
        return best;
    }

    private static Vector2 AnchorPosition(Point16 origin)
    {
        // Centered on the 2-wide base, feet on the ground row just below the 3-tall body.
        float centerX = (origin.X + 1) * 16f;
        float feetY = (origin.Y + 3) * 16f;
        return new Vector2(centerX - 10f, feetY - 42f);
    }

    private static Rectangle DecoyHitbox(Point16 origin)
    {
        Vector2 pos = AnchorPosition(origin);
        return new Rectangle((int)pos.X, (int)pos.Y, 20, 42);
    }

    private int FindFreeSlot()
    {
        for (int i = Main.maxPlayers - 2; i >= 0; i--)
        {
            if (i == Main.myPlayer || decoys.ContainsValue(i))
            {
                continue;
            }
            Player p = Main.player[i];
            if (p == null || !p.active)
            {
                return i;
            }
        }
        return -1;
    }

    private void ClearSlot(int slot)
    {
        if (slot < 0 || slot >= Main.maxPlayers)
        {
            return;
        }
        decoyPlayers.Remove(slot);
        Main.player[slot].active = false;
        Main.player[slot] = new Player();
    }

    private void RefreshSnapshot()
    {
        List<int> slots = new();
        foreach (int slot in decoys.Values)
        {
            if (slot >= 0)
            {
                slots.Add(slot);
            }
        }
        decoySlotSnapshot = slots.ToArray();
    }

    public override void OnWorldUnload()
    {
        foreach (int slot in decoys.Values)
        {
            ClearSlot(slot);
        }
        decoys.Clear();
        decoyPlayers.Clear();
        damageTextCooldowns.Clear();
        RefreshSnapshot();
    }
}
