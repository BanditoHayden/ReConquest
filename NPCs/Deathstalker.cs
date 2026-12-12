using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.NPCs
{
    public class Deathstalker : ModNPC
    {
        private const int FrameCount = 15;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = FrameCount;
        }

        public override void SetDefaults()
        {
            NPC.CloneDefaults(NPCID.WallCreeper);
            NPC.aiStyle = NPCAIStyleID.Fighter;
            AIType = 0;
           
        }

        public override void PostAI()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            if (HasWallBehind(NPC))
                NPC.Transform(ModContent.NPCType<Deathwall>());
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.spriteDirection = NPC.direction;

            if (NPC.velocity.Y != 0f)
            {
                // Airborne: hold the last frame
                NPC.frame.Y = (FrameCount - 1) * frameHeight;
                return;
            }

            // Walk cycle; animation speed scales with movement speed (lower threshold = faster)
            NPC.frameCounter += Math.Abs(NPC.velocity.X);
            if (NPC.frameCounter >= 6)
            {
                NPC.frameCounter = 0;
                NPC.frame.Y += frameHeight;
            }

            // Keep within the walk frames (skip the airborne frame)
            if (NPC.frame.Y >= (FrameCount - 1) * frameHeight)
                NPC.frame.Y = 0;
        }

        public static bool HasWallBehind(NPC npc)
        {
            Point p = npc.Center.ToTileCoordinates();
            return WorldGen.InWorld(p.X, p.Y) && Main.tile[p].WallType > 0;
        }
    }
    public class Deathwall : ModNPC
    {
        private const int FrameCount = 15;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = FrameCount;
        }

        public override void SetDefaults()
        {
            NPC.CloneDefaults(NPCID.WallCreeperWall);
            NPC.aiStyle = NPCAIStyleID.Spider;
            AIType = 0;
            NPC.noGravity = true;
        }

        public override void PostAI()
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
                return;

            if (!Deathstalker.HasWallBehind(NPC))
                NPC.Transform(ModContent.NPCType<Deathstalker>());
        }

        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter += NPC.velocity.Length();
            if (NPC.frameCounter >= 8)
            {
                NPC.frameCounter = 0;
                NPC.frame.Y = (NPC.frame.Y + frameHeight) % (FrameCount * frameHeight);
            }
        }
    }
}

