using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using StrawMan.Content.Tiles;

namespace StrawMan.Content.Items;

public class StrawManItem : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<StrawManTile>());
        Item.width = 24;
        Item.height = 34;
        Item.value = Item.buyPrice(silver: 10);
        Item.rare = ItemRarityID.Blue;
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.Wood, 10)
            .AddIngredient(ItemID.Hay, 50)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}
