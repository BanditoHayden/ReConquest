using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;
using static ReConquest.Assets.Common.Helpers;

namespace ReConquest.NPCs
{
    public class IceHead : ModNPC
    {
        public override void SetStaticDefaults()
        {
            // DisplayName.SetDefault("Ice Head");
            Main.npcFrameCount[NPC.type] = 5;
            NPCID.Sets.NPCBestiaryDrawModifiers drawModifiers = new NPCID.Sets.NPCBestiaryDrawModifiers
            {
                Velocity = 1f,
                Direction = -1

            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifiers);
        }
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.UndergroundSnow,

                new FlavorTextBestiaryInfoElement("This fish is found in the underground tundra. It has a large ice block for a head, which it drags along the bottom of pockets of water."),

            });
        }
        public override void SetDefaults()
        {
            NPC.width = 58;
            NPC.height = 22;
            NPC.damage = 20;
            NPC.defense = 0;
            NPC.lifeMax = 55;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.knockBackResist = 0.65f;
            NPC.aiStyle = NPCAIStyleID.Piranha;
            NPC.noGravity = true;
            NPC.npcSlots = 0;
            AIType = NPCID.CorruptGoldfish;
            NPC.dontTakeDamageFromHostiles = false;
        }
        private enum Frame
        {
            Frame1,
            Frame2,
            Frame3,
            Frame4,
            Frame5
        }
        public override void HitEffect(NPC.HitInfo hit)
        {
            if (NPC.life <= 0)
            {
                Gore.NewGore(NPC.GetSource_Death(), NPC.position, NPC.velocity, Mod.Find<ModGore>("IceFish1").Type, 1f);
                Gore.NewGore(NPC.GetSource_Death(), NPC.position, NPC.velocity, Mod.Find<ModGore>("IceFish2").Type, 1f);
            }
        }
        private int chargeTimer;    
        private int cooldown = 120;
        private const int Telegraph = 30;
        private const int DashTime = 25;
        private const int CooldownTime = 180;

        public override void ReceiveExtraAI(BinaryReader reader) => chargeTimer = reader.ReadInt32();
        public override void SendExtraAI(BinaryWriter writer) => writer.Write(chargeTimer);
        
        public override bool PreAI()
        {
            if (chargeTimer == 0)
            {
                cooldown--;

                if (cooldown <= 0 && NPC.wet && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    NPC.TargetClosest();
                    Player target = Main.player[NPC.target];

                    if (target.active && !target.dead
                        && NPC.Distance(target.Center) < 350f
                        && Collision.CanHit(NPC.position, NPC.width, NPC.height, target.position, target.width, target.height))
                    {
                        chargeTimer = 1;
                        NPC.netUpdate = true;
                    }
                }
                return true;   
            }

            chargeTimer++;

            if (chargeTimer <= Telegraph)
            {
                NPC.velocity *= 0.85f;
                NPC.position.X += Main.rand.NextFloat(-1f, 1f);
                OutlineNPC.AddOutline(NPC, 2, Color.Cyan);  

                if (chargeTimer == Telegraph && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Player target = Main.player[NPC.target];
                    Vector2 dir = NPC.DirectionTo(target.Center);
                    NPC.velocity = dir * 9f;
                    NPC.direction = NPC.spriteDirection = dir.X >= 0 ? 1 : -1;
                    NPC.netUpdate = true;
                }
            }
            else if (chargeTimer > Telegraph + DashTime || !NPC.wet)
            {
                chargeTimer = 0;
                cooldown = CooldownTime;
                NPC.netUpdate = true;
                return true;
            }
            else
            {
               
                if (Main.rand.NextBool(2))
                    Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Ice, 0f, 0f, 0, default, 1.2f);
            }

            return false;  
        }

        public override void PostAI()
        {
            if (Main.rand.NextBool(8))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Ice, 0f, 0f, 150, default, 0.9f);
                d.noGravity = true;
                d.velocity *= 0.3f;
            }
            Lighting.AddLight(NPC.Center, 0.1f, 0.25f, 0.35f);
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo hurtInfo)
        {
            target.AddBuff(BuffID.Chilled, 180);
        }
        public override float SpawnChance(NPCSpawnInfo spawnInfo)
        {
            if (spawnInfo.Player.ZoneSnow && spawnInfo.Player.ZoneRockLayerHeight && spawnInfo.Water)
            {
                return 0.3f;
            }
            else
                return 0f;
        }
        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter++;
            NPC.spriteDirection = NPC.direction;

            if (NPC.frameCounter < 5)
            {
                NPC.frame.Y = (int)Frame.Frame1 * frameHeight;
            }
            else if (NPC.frameCounter < 10)
            {
                NPC.frame.Y = (int)Frame.Frame2 * frameHeight;
            }
            else if (NPC.frameCounter < 15)
            {
                NPC.frame.Y = (int)Frame.Frame3 * frameHeight;
            }
            else if (NPC.frameCounter < 16)
            {
                NPC.frame.Y = (int)Frame.Frame4 * frameHeight;
            }
            else if (NPC.frameCounter < 20)
            {
                NPC.frame.Y = (int)Frame.Frame5 * frameHeight;
            }
            else
            {
                NPC.frameCounter = 0;
            }

        }
    }
}

