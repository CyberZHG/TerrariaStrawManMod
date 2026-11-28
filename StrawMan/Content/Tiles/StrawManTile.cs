using Terraria.ModLoader;
using StrawMan.Content.Items;

namespace StrawMan.Content.Tiles;

public class StrawManTile : StrawManBaseTile
{
    public override string ActivatedTexturePath => "StrawMan/Content/Tiles/StrawManTile_Activated";

    protected override int HoverIconItemType => ModContent.ItemType<StrawManItem>();
}
