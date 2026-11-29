using System.IO;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using StrawMan.Common.Systems;

namespace StrawMan;

public class StrawMan : Mod
{
    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        byte msg = reader.ReadByte();
        StrawManSystem system = StrawManSystem.Instance;

        switch (msg)
        {
            case StrawManSystem.MsgToggleRequest:
            {
                var origin = new Point16(reader.ReadInt16(), reader.ReadInt16());
                if (Main.netMode == NetmodeID.Server)
                {
                    system.HandleToggleRequest(origin);
                }
                break;
            }
            case StrawManSystem.MsgSetState:
            {
                var origin = new Point16(reader.ReadInt16(), reader.ReadInt16());
                bool activated = reader.ReadBoolean();
                int slot = activated ? reader.ReadInt32() : -1;
                if (Main.netMode == NetmodeID.MultiplayerClient)
                {
                    system.HandleSetState(origin, activated, slot);
                }
                break;
            }
            case StrawManSystem.MsgRequestFullSync:
            {
                if (Main.netMode == NetmodeID.Server)
                {
                    system.HandleFullSyncRequest(whoAmI);
                }
                break;
            }
            default:
                Logger.Warn($"Unknown StrawMan packet type: {msg}");
                break;
        }
    }
}
