using Microsoft.Xna.Framework;
using ReConquest.Projectiles.Hostile;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;
using static ReConquest.Assets.Common.Helpers;

namespace ReConquest.NPCs
{
    public class FloralThreat : ModNPC
    {
        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 8;
            NPCID.Sets.NPCBestiaryDrawModifiers drawModifiers = new NPCID.Sets.NPCBestiaryDrawModifiers(0)
            {
                Velocity = 1f,
                Direction = -1

            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifiers);
        }
        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
                BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Jungle,

                new FlavorTextBestiaryInfoElement("A mutated flower, it wanders aimlessy spreading its spores."),

            });
        }
        private float lastState = -1f;
        private enum ActionState
        {
            Asleep,
            Notice,
            Move,
            Spit,
        }
        private enum Frame
        {
            Asleep,
            Move1,
            Move2,
            Move3,
            Spit1,
            Spit2,
            Spit3,
            Spit4,
        }
        public override void SetDefaults()
        {
            NPC.width = 40;
            NPC.height = 32;
            NPC.damage = 30;
            NPC.defense = 5;
            NPC.lifeMax = 60;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath9;
            NPC.value = 60f;
            NPC.knockBackResist = 0f;
            NPC.aiStyle = -1;
            NPC.lavaImmune = false;
            NPC.noGravity = false;
            NPC.noTileCollide = false;
        }
        public ref float AI_State => ref NPC.ai[0];
        public ref float AI_Timer => ref NPC.ai[1];

        private void FallAsleep()
        {
            NPC.TargetClosest(true);

            if (NPC.HasValidTarget && Main.player[NPC.target].Distance(NPC.Center) < 500f)
            {
                AI_State = (float)ActionState.Notice;
                AI_Timer = 0;
            }
        }

        private void Notice()
        {
            if (Main.player[NPC.target].Distance(NPC.Center) < 1250f)
            {
                AI_Timer++;

                if (AI_Timer >= 20)
                {
                    AI_State = (float)ActionState.Move;
                    AI_Timer = 0;
                }
            }
            else
            {
                NPC.TargetClosest(true);

                if (!NPC.HasValidTarget || Main.player[NPC.target].Distance(NPC.Center) > 500f)
                {
                    AI_State = (float)ActionState.Asleep;
                    AI_Timer = 0;
                }
            }
        }

        private void Move()
        {
            Player target = Main.player[NPC.target];
            float dist = target.Distance(NPC.Center);

            if (dist < 1250f)
            {
                // only horizontal movement, so gravity still works
                NPC.direction = target.Center.X > NPC.Center.X ? 1 : -1;
                NPC.velocity.X = NPC.direction * 2f;
                AI_Timer++;

                // spore trail
                if (Main.rand.NextBool(5))
                {
                    Dust d = Dust.NewDustDirect(NPC.BottomLeft, NPC.width, 6, DustID.JungleSpore, -NPC.direction * 0.5f, -0.5f, 100, default, 0.9f);
                    d.noGravity = true;
                }
            }
            else
            {
                NPC.velocity.X *= 0.8f;
            }

            // step up single-tile ledges (aiStyle -1 doesn't do this on its own)
            Collision.StepUp(ref NPC.position, ref NPC.velocity, NPC.width, NPC.height, ref NPC.stepSpeed, ref NPC.gfxOffY);

            if (Main.netMode != NetmodeID.MultiplayerClient && dist < 350f && AI_Timer >= 30)
            {
                AI_State = (float)ActionState.Spit;
                AI_Timer = 0;
                NPC.netUpdate = true;
            }
        }

        private void Spit()
        {
            NPC.velocity.X = 0f;   // stand still but keep gravity

            if (NPC.HasValidTarget && Main.netMode != NetmodeID.MultiplayerClient)
            {
                AI_Timer++;

                if (AI_Timer >= 41)
                {
                    Lob();
                    AI_Timer = 0;
                    AI_State = (float)ActionState.Notice;
                    NPC.netUpdate = true;
                }
            }
        }

        private void Lob()
        {
            var source = NPC.GetSource_FromAI();
            Vector2 position = NPC.Center;
            Player target = Main.player[NPC.target];

            // aim an arc that lands at the player's feet
            Vector2 to = target.Bottom - position;
            float flightTime = MathHelper.Clamp(to.Length() / 6f, 30f, 60f);
            Vector2 velocity = new Vector2(to.X / flightTime, to.Y / flightTime - 0.5f * FloralGlob.Gravity * flightTime);
            Projectile.NewProjectile(source, position, velocity, ModContent.ProjectileType<FloralGlob>(), NPC.damage, 0f, Main.myPlayer);
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (NPC.life <= 0)
            {
                Gore.NewGore(NPC.GetSource_Death(), NPC.Center, Main.rand.NextVector2Circular(2f, 2f), Mod.Find<ModGore>("Floral1").Type, 1f);
                Gore.NewGore(NPC.GetSource_Death(), NPC.Center, Main.rand.NextVector2Circular(2f, 2f), Mod.Find<ModGore>("Floral2").Type, 1f);

                // death spore burst
                for (int i = 0; i < 30; i++)
                {
                    Dust d = Dust.NewDustDirect(NPC.position, NPC.width, NPC.height, DustID.JungleSpore, 0f, 0f, 100, default, 1.4f);
                    d.velocity = Main.rand.NextVector2Circular(4f, 4f);
                    d.noGravity = true;
                }

                // poison anyone caught in it (each client handles its own player)
                if (!Main.dedServ)
                {
                    Player p = Main.LocalPlayer;
                    if (p.active && !p.dead && p.Distance(NPC.Center) < 110f)
                        p.AddBuff(BuffID.Poisoned, 240);
                }
            }
        }

        private int spitTicks;
        public override void AI()
        {
            if (AI_State == (float)ActionState.Spit)
            {
                if (lastState != (float)ActionState.Spit)
                {
                    spitTicks = 0;
                    OutlineNPC.AddOutline(NPC, 25, Color.LimeGreen);
                }

                spitTicks++;
                if (spitTicks == 25)
                {
                    OutlineNPC.AddOutline(NPC, 20, Color.Red);
                    SoundEngine.PlaySound(SoundID.Item17 with { Pitch = -0.2f, Volume = 0.7f }, NPC.Center);
                }
            }

            lastState = AI_State;

            switch (AI_State)
            {
                case (float)ActionState.Asleep:
                    FallAsleep();
                    break;
                case (float)ActionState.Notice:
                    Notice();
                    break;
                case (float)ActionState.Move:
                    Move();
                    break;
                case (float)ActionState.Spit:
                    Spit();
                    break;
            }
        }
        public override void FindFrame(int frameHeight)
        {
            NPC.spriteDirection = NPC.direction;

            switch (AI_State)
            {
                case (float)ActionState.Asleep:
                    NPC.frame.Y = (int)Frame.Asleep * frameHeight;
                    break;
                case (float)ActionState.Notice:
                    if (AI_Timer < 10)
                    {
                        NPC.frame.Y = (int)Frame.Move1 * frameHeight;
                    }
                    else
                    {
                        NPC.frame.Y = (int)Frame.Asleep * frameHeight;
                    }
                    break;
                case (float)ActionState.Move:
                    NPC.frameCounter++;
                    if (NPC.frameCounter < 10)
                    {
                        NPC.frame.Y = (int)Frame.Move1 * frameHeight;
                    }
                    else if (NPC.frameCounter < 20)
                    {
                        NPC.frame.Y = (int)Frame.Move2 * frameHeight;
                    }
                    else if (NPC.frameCounter < 30)
                    {
                        NPC.frame.Y = (int)Frame.Move3 * frameHeight;
                    }
                    else
                    {
                        NPC.frameCounter = 0;
                    }
                    break;
                case (float)ActionState.Spit:
                    NPC.frameCounter++;
                    if (NPC.frameCounter < 10)
                    {
                        NPC.frame.Y = (int)Frame.Spit1 * frameHeight;
                    }
                    else if (NPC.frameCounter < 20)
                    {
                        NPC.frame.Y = (int)Frame.Spit2 * frameHeight;
                    }
                    else if (NPC.frameCounter < 30)
                    {
                        NPC.frame.Y = (int)Frame.Spit3 * frameHeight;
                    }
                    else if (NPC.frameCounter < 40)
                    {
                        NPC.frame.Y = (int)Frame.Spit4 * frameHeight;
                    }

                    else
                    {
                        NPC.frameCounter = 0;
                    }
                    break;
            }
        }
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.Common(ItemID.Vine, 3));
        }
        public override float SpawnChance(NPCSpawnInfo spawnInfo)
        {
            if (spawnInfo.Player.ZoneJungle && NPC.CountNPCS(ModContent.NPCType<FloralThreat>()) != 3)
            {
                return 0.1f;
            }
            else
                return 0f;
        }

    }
}
