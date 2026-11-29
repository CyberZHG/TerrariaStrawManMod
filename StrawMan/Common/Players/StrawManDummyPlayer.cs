using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using StrawMan.Common.Systems;

namespace StrawMan.Common.Players;

public class StrawManDummyPlayer : ModPlayer
{
    public bool IsDecoy;
    public Vector2 Anchor;

    public override bool PreKill(double damage, int hitDirection, bool pvp, ref bool playSound, ref bool genDust, ref PlayerDeathReason damageSource)
    {
        if (!IsDecoy)
        {
            return true;
        }
        Player.statLife = Player.statLifeMax2;
        return false;
    }

    public override void PreUpdate()
    {
        if (!IsDecoy)
        {
            return;
        }
        Player.position = Anchor;
        Player.velocity = Vector2.Zero;
        Player.gravDir = 1f;
        Player.dead = false;
        Player.statLife = Player.statLifeMax2;
        Player.breath = Player.breathMax;
    }

    public override void PostUpdate()
    {
        if (!IsDecoy)
        {
            return;
        }
        Player.position = Anchor;
        Player.velocity = Vector2.Zero;
    }

    public override void HideDrawLayers(PlayerDrawSet drawInfo)
    {
        if (!IsDecoy)
        {
            return;
        }
        foreach (PlayerDrawLayer layer in PlayerDrawLayerLoader.Layers)
        {
            layer.Hide();
        }
    }

    public override void OnEnterWorld()
    {
        if (Main.netMode == NetmodeID.MultiplayerClient)
        {
            StrawManSystem.Instance.SendFullSyncRequest();
        }
    }
}
