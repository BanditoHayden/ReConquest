using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;
using static ReConquest.Assets.Common.Helpers;

namespace ReConquest.NPCs
{
    public class Deathstalker : ModNPC
    {
        private const int MaxStacks = 5;
        private const int DecayTicks = 900;      
        private const float SightRange = 450f;
        private const int GazeTicks = 45;       

        public int Stacks => (int)NPC.ai[0];
        private ref float DecayTimer => ref NPC.ai[1];

        private int gazeTimer;
        private int lastStacks;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 15;   
        }
        private const int FrameCount = 15;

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
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Desert,
                new FlavorTextBestiaryInfoElement("It feeds on the carnage around it, growing stronger with every kill. Its stare dims the world.")
            });
        }

        public override void SetDefaults()
        {
            NPC.width = 56;
            NPC.height = 30;
            NPC.damage = 22;
            NPC.defense = 8;
            NPC.lifeMax = 90;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
            NPC.knockBackResist = 0.3f;
            NPC.aiStyle = NPCAIStyleID.Fighter;
            NPC.value = 100f;
            AIType = NPCID.ZombieMushroom;     
            AnimationType = NPCID.ZombieMushroom;
        }

        public void Empower()
        {
            if (Stacks >= MaxStacks) return;

            NPC.ai[0]++;
            DecayTimer = 0;

            int heal = NPC.lifeMax / 10;
            NPC.life = Math.Min(NPC.lifeMax, NPC.life + heal);
            NPC.HealEffect(heal);
            NPC.netUpdate = true;
        }

        public override void PostAI()
        {
            NPC.damage = (int)(NPC.defDamage * (1f + 0.15f * Stacks));
            NPC.defense = NPC.defDefense + 2 * Stacks;
            NPC.scale = 1f + 0.06f * Stacks;

            if (Main.netMode != NetmodeID.MultiplayerClient && Stacks > 0)
            {
                DecayTimer++;
                if (DecayTimer >= DecayTicks)
                {
                    NPC.ai[0] -= 1f;
                    DecayTimer = 0;
                    NPC.netUpdate = true;
                }
            }

            if (Stacks != lastStacks)
            {
                if (Stacks > lastStacks)
                {
                    OutlineNPC.AddOutline(NPC, 30, Color.OrangeRed);
                    SoundEngine.PlaySound(SoundID.Item45 with { Pitch = -0.3f }, NPC.Center);
                    for (int i = 0; i < 12; i++)
                        Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Torch, 0f, -2f);
                }
                lastStacks = Stacks;
            }

            if (Stacks > 0 && Main.rand.NextBool(6))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Torch, 0f, -1f, 100, default, 0.8f + 0.1f * Stacks);
                d.noGravity = true;
            }

            if (!Main.dedServ)
                Gaze();
        }

        private void Gaze()
        {
            Player p = Main.LocalPlayer;

            bool sees = p.active && !p.dead
                && NPC.Distance(p.Center) < SightRange
                && Math.Sign(p.Center.X - NPC.Center.X) == NPC.direction    
                && Collision.CanHit(NPC.position, NPC.width, NPC.height, p.position, p.width, p.height);

            if (!sees)
            {
                gazeTimer = Math.Max(0, gazeTimer - 2);
                return;
            }

            gazeTimer++;

            if (gazeTimer < GazeTicks)
            {
                OutlineNPC.AddOutline(NPC, 2, Color.Orange);  
                return;
            }

            if (gazeTimer == GazeTicks)
                SoundEngine.PlaySound(SoundID.Item17 with { Pitch = -0.2f }, NPC.Center);

            p.AddBuff(BuffID.Blackout, 180);  
        }

        public override Color? GetAlpha(Color drawColor)
        {
            return Color.Lerp(drawColor, Color.OrangeRed, 0.12f * Stacks); 
        }

        public override float SpawnChance(NPCSpawnInfo spawnInfo)
        {
            return spawnInfo.Player.ZoneDesert && !spawnInfo.Player.ZoneBeach ? 0.25f : 0f;
        }
    }

    
    public class ScorpionFeedGlobal : GlobalNPC
    {
        public override void OnKill(NPC npc)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient) return;

            int scorpion = ModContent.NPCType<Deathstalker>();
            if (npc.type == scorpion || npc.friendly || npc.CountsAsACritter || npc.lifeMax <= 5 || npc.SpawnedFromStatue)
                return;

            for (int i = 0; i < Main.maxNPCs; i++)
            {
                NPC other = Main.npc[i];
                if (other.active && other.type == scorpion && other.Distance(npc.Center) < 1600f)
                    (other.ModNPC as Deathstalker)?.Empower();
            }
        }
    }
}

