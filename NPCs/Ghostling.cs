using Microsoft.Xna.Framework;
using ReConquest.Items.Materials;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.Utilities;

namespace ReConquest.NPCs
{
    public class Ghostling : ModNPC
    {
        private Vector2 destination;

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 3;
            NPCID.Sets.NPCBestiaryDrawModifiers drawModifiers = new NPCID.Sets.NPCBestiaryDrawModifiers(0)
            {
                Velocity = 1f,
                Direction = -1

            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifiers);
        }
        private enum ActionState
        {
            Check,
            Chase,
            Stop,
            Teleport,
        }
        public override void SetDefaults()
        {
            NPC.width = 42;
            NPC.height = 45;
            NPC.damage = 15;
            NPC.defense = 10;
            NPC.lifeMax = 100;
            NPC.HitSound = SoundID.NPCHit54;
            NPC.DeathSound = SoundID.NPCDeath52;
            NPC.value = 60f;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.lavaImmune = false;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
        }
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Graveyard,

                new FlavorTextBestiaryInfoElement(""),
            });
        }

        public override void SendExtraAI(BinaryWriter writer) => writer.WriteVector2(destination);
        public override void ReceiveExtraAI(BinaryReader reader) => destination = reader.ReadVector2();
        private bool targetWasImmune;
        public ref float AI_State => ref NPC.ai[0];
        public ref float AI_Timer => ref NPC.ai[1];
        public ref float TeleportCount => ref NPC.ai[2];

        public override void AI()
        {
            Player player = Main.player[NPC.target];
            NPC.spriteDirection = player.Center.X < NPC.Center.X ? -1 : 1;

            switch (AI_State)
            {
                case (float)ActionState.Check:
                    FallAsleep();
                    break;
                case (float)ActionState.Chase:
                    Chase();
                    break;
                case (float)ActionState.Stop:
                    Stop();
                    break;
                case (float)ActionState.Teleport:
                    Teleport();
                    break;
            }
        }

        private void FallAsleep()
        {
            NPC.TargetClosest(true);

            if (NPC.HasValidTarget && Main.player[NPC.target].Distance(NPC.Center) < 500f)
            {
                AI_State = (float)ActionState.Chase;
                AI_Timer = 0;
                NPC.netUpdate = true;
            }
        }

        private void Chase()
        {
            NPC.friendly = false;
            NPC.dontTakeDamage = false;
            NPC.alpha = 0;
            AI_Timer++;

            Player target = Main.player[NPC.target];

          
            float speed = 2f + 0.4f * Math.Min(TeleportCount, 5f);
            Vector2 toPlayer = NPC.DirectionTo(target.Center);
            Vector2 sway = toPlayer.RotatedBy(MathHelper.PiOver2) * (float)Math.Sin(AI_Timer * 0.08f) * 0.6f;
            NPC.velocity = Vector2.Lerp(NPC.velocity, toPlayer * speed + sway, 0.08f);

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                
                Rectangle reach = target.Hitbox;
                reach.Inflate(24, 24);
                bool hitPlayer = target.immune && !targetWasImmune && NPC.Hitbox.Intersects(reach);
                targetWasImmune = target.immune;

                if (hitPlayer || AI_Timer >= 360)
                {
                    AI_State = (float)ActionState.Stop;
                    AI_Timer = 0;
                    NPC.netUpdate = true;
                }
            }
        }

        private void Stop()
        {
            AI_Timer++;
            NPC.friendly = true;                    
            NPC.dontTakeDamage = NPC.alpha > 120;   
            NPC.velocity *= 0.9f;
            NPC.alpha = Math.Min(255, NPC.alpha + 8);

            if (Main.rand.NextBool(2))
            {
                Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.Smoke, 0f, -1f, 100, default, 1.2f);
                d.noGravity = true;
            }

            if (NPC.alpha >= 255 && Main.netMode != NetmodeID.MultiplayerClient)
            {
                Player target = Main.player[NPC.target];
                destination = target.Center + Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(220f, 320f);
                NPC.Center = destination;        
                TeleportCount++;
                AI_State = (float)ActionState.Teleport;
                AI_Timer = 0;
                NPC.netUpdate = true;
            }
        }

        private void Teleport()
        {
            AI_Timer++;
            NPC.velocity = Vector2.Zero;
            NPC.friendly = true;
            NPC.dontTakeDamage = true;

            if (AI_Timer == 1)
                SoundEngine.PlaySound(SoundID.Item8 with { Pitch = -0.4f }, NPC.Center);

            if (AI_Timer < 30)
            {
                Vector2 off = Main.rand.NextVector2CircularEdge(1f, 1f) * (60f * (1f - AI_Timer / 30f) + 8f);
                Dust d = Dust.NewDustPerfect(NPC.Center + off, DustID.Smoke, -off * 0.1f, 100, default, 1.3f);
                d.noGravity = true;
            }
            else
            {
                NPC.alpha = Math.Max(0, NPC.alpha - 8);

                if (NPC.alpha <= 0 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Player target = Main.player[NPC.target];
                    NPC.velocity = NPC.DirectionTo(target.Center) * 6f;   
                    AI_State = (float)ActionState.Chase;
                    AI_Timer = 0;
                    NPC.netUpdate = true;
                }
            }
        }

        private enum Frame
        {
            Frame1,
            Frame2,
            Frame3
        }
        public override void OnKill()
        {
            for (int i = 0; i < 5; i++)
            {
                Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.SteampunkSteam);
            }
        }
        public override void FindFrame(int frameHeight)
        {
            NPC.frameCounter++;

            if (NPC.frameCounter < 10)
            {
                NPC.frame.Y = (int)Frame.Frame1 * frameHeight;
            }
            else if (NPC.frameCounter < 20)
            {
                NPC.frame.Y = (int)Frame.Frame2 * frameHeight;
            }
            else if (NPC.frameCounter < 30)
            {
                NPC.frame.Y = (int)Frame.Frame3 * frameHeight;
            }
            else
            {
                NPC.frameCounter = 0;
            }
        }
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<SoulPiece>(), 10, 1, 3));
        }
        public override float SpawnChance(NPCSpawnInfo spawnInfo)
        {
            if (spawnInfo.Player.ZoneGraveyard && !Main.dayTime)
            {
                return 0.3f;
            }
            else
                return 0f;
        }
    }
}
