using System.ComponentModel;
using Terraria.ModLoader;
using Terraria.ModLoader.Config;

namespace StrawMan.Common.Config;

public class StrawManConfig : ModConfig
{
    public override ConfigScope Mode => ConfigScope.ServerSide;

    [Range(0, 10000)]
    [Increment(50)]
    [DefaultValue(200)]
    public int DecoyAggro;

    public static int Aggro
    {
        get
        {
            StrawManConfig config = ModContent.GetInstance<StrawManConfig>();
            return config?.DecoyAggro ?? 200;
        }
    }
}
