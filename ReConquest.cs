using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Assets.Common;
using ReConquest.Assets.Particles;
using ReConquest.Subworlds;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest
{
	// Please read https://github.com/tModLoader/tModLoader/wiki/Basic-tModLoader-Modding-Guide#mod-skeleton-contents for more information about the various files in a mod.
	public class ReConquest : Mod
    {
        public static ReConquest Instance;
        public override void HandlePacket(BinaryReader reader, int whoAmI)
        {
            byte type = reader.ReadByte();

            switch (type)
            {
                case 0:
                    string name = reader.ReadString();
                    if (Main.netMode == NetmodeID.Server)
                        global::ReConquest.Subworlds.TileBarrierSystem.Spawn(name);
                    break;
                case ArenaPackets.Activate:   // 1: client asks the server to start an arena
                    if (Main.netMode == NetmodeID.Server)
                        ModContent.GetInstance<ArenaSystem>().ReceiveActivate(reader);
                    break;
                case ArenaPackets.State:      // 2: server tells clients it started or stopped
                    if (Main.netMode == NetmodeID.MultiplayerClient)
                        ModContent.GetInstance<ArenaSystem>().ReceiveState(reader);
                    break;
                case ArenaPackets.Remaining: 
                    if (Main.netMode == NetmodeID.MultiplayerClient)
                        ModContent.GetInstance<ArenaSystem>().ReceiveRemaining(reader);
                    break;
                case TileBarrierSystem.PacketId:
                    if (Main.netMode == NetmodeID.MultiplayerClient)
                        TileBarrierSystem.ReceiveState(reader);
                    break;
            }
        }
        public override void Load()
        {
            Instance = this;

            if (Main.netMode != NetmodeID.Server)
            {
                Asset<Effect> darkDawn = ModContent.Request<Effect>("ReConquest/Assets/Shaders/DarkDawnSS", AssetRequestMode.AsyncLoad);
                Filters.Scene["FlashLight"] = new Filter(new ScreenShaderData(darkDawn, "DarkDawnSSfl"), EffectPriority.VeryHigh);
                Filters.Scene["FlashLight"].Load();

                Filters.Scene["Distortion"] = new Filter(new ScreenShaderData(darkDawn, "DarkDawnSSdist"), EffectPriority.VeryHigh);
                Filters.Scene["Distortion"].Load();

                Asset<Effect> blur = ModContent.Request<Effect>("ReConquest/Assets/Shaders/GaussianBlur", AssetRequestMode.AsyncLoad);
                Filters.Scene["GaussianBlur"] = new Filter(new ScreenShaderData(blur, "Test"), EffectPriority.High);
                Filters.Scene["GaussianBlur"].Load();

                Asset<Effect> shockwave = ModContent.Request<Effect>("ReConquest/Assets/Shaders/ShockwaveEffect", AssetRequestMode.AsyncLoad);
                Filters.Scene["Shockwave"] = new Filter(new ScreenShaderData(shockwave, "Shockwave"), EffectPriority.VeryHigh);
                Filters.Scene["Shockwave"].Load();
            }
        }
    }
}
