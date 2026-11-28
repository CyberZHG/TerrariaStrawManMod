using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ObjectData;
using StrawMan.Common.Systems;

namespace StrawMan.Content.Tiles;

public abstract class StrawManBaseTile : ModTile
{
    public abstract string ActivatedTexturePath { get; }

    protected abstract int HoverIconItemType { get; }

    private Asset<Texture2D> activatedTexture;

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileNoAttach[Type] = true;
        Main.tileLavaDeath[Type] = false;
        Main.tileWaterDeath[Type] = false;
        TileID.Sets.DisableSmartCursor[Type] = true;

        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.newTile.Width = 2;
        TileObjectData.newTile.Height = 3;
        TileObjectData.newTile.CoordinateWidth = 16;
        TileObjectData.newTile.CoordinateHeights = new[] { 16, 16, 16 };
        TileObjectData.newTile.CoordinatePadding = 2;
        TileObjectData.newTile.Origin = new Point16(0, 2);
        TileObjectData.newTile.AnchorBottom = new AnchorData(
            AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.Table,
            TileObjectData.newTile.Width, 0);
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.newTile.StyleHorizontal = true;
        TileObjectData.addTile(Type);

        AddMapEntry(new Color(190, 160, 95), CreateMapEntryName());
        DustType = DustID.Hay;

        if (!Main.dedServ)
        {
            activatedTexture = ModContent.Request<Texture2D>(ActivatedTexturePath);
        }
    }

    private static Point16 GetOrigin(int i, int j)
    {
        Tile tile = Main.tile[i, j];
        int subX = tile.TileFrameX % 36 / 18; // 0..1 within the 2-wide object
        int subY = tile.TileFrameY % 54 / 18; // 0..2 within the 3-tall object
        return new Point16(i - subX, j - subY);
    }

    public override bool RightClick(int i, int j)
    {
        StrawManSystem.Instance.RequestToggle(GetOrigin(i, j));
        SoundEngine.PlaySound(SoundID.Mech, new Vector2(i * 16, j * 16));
        return true;
    }

    public override void MouseOver(int i, int j)
    {
        Player player = Main.LocalPlayer;
        bool active = StrawManSystem.Instance.IsActivated(GetOrigin(i, j));

        player.cursorItemIconEnabled = true;
        player.cursorItemIconID = HoverIconItemType;
        player.cursorItemIconText = Language.GetTextValue(
            active ? "Mods.StrawMan.HoverText.Activated" : "Mods.StrawMan.HoverText.Unactivated");
    }

    public override void KillMultiTile(int i, int j, int tileFrameX, int tileFrameY)
    {
        StrawManSystem.Instance.EnsureDeactivated(new Point16(i, j));
    }

    public override bool PreDraw(int i, int j, SpriteBatch spriteBatch)
    {
        if (activatedTexture == null || !StrawManSystem.Instance.IsActivated(GetOrigin(i, j)))
        {
            return true;
        }

        Tile tile = Main.tile[i, j];
        Vector2 offset = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
        Vector2 drawPos = new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y) + offset;
        var frame = new Rectangle(tile.TileFrameX % 36, tile.TileFrameY % 54, 16, 16);
        Color color = Lighting.GetColor(i, j);

        spriteBatch.Draw(activatedTexture.Value, drawPos, frame, color, 0f, Vector2.Zero, 1f, SpriteEffects.None, 0f);
        return false;
    }
}
