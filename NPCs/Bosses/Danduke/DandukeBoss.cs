
using Microsoft.Xna.Framework;
using ReConquest.Assets.Common;
using ReConquest.Assets.Particles;
using ReConquest.Assets.Systems;
using ReConquest.Items.BossBags;
using ReConquest.Items.Tiles;
using ReConquest.Items.Weapons.Magic;
using ReConquest.Items.Weapons.Melee;
using ReConquest.Items.Weapons.Ranged;
using ReConquest.Projectiles.Hostile;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.ItemDropRules;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.NPCs.Bosses.Danduke
{
    [AutoloadBossHead]

    public class DandukeBoss : ModNPC
    {
        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[NPC.type] = 6;
        }
        public override void SetDefaults()
        {
            NPC.lifeMax = 5500;
            NPC.damage = 0;
            NPC.defense = 26;
            NPC.knockBackResist = 0f;
            NPC.width = 30;
            NPC.height = 38;
            NPC.velocity.X *= 10f;
            NPC.velocity.Y *= 10f;
            NPC.boss = true;
            NPC.lavaImmune = false;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.HitSound = SoundID.NPCHit1;
            NPC.BossBar = ModContent.GetInstance<BossBar.DandukeBossBar>();

            NPCDebuffImmunityData debuffData = new NPCDebuffImmunityData
            {
                SpecificallyImmuneTo = new int[]
                {
                    BuffID.ChaosState
                }
            };


            if (!Main.dedServ)
            {
                Music = MusicLoader.GetMusicSlot(Mod, "Assets/Music/DandukeTheme");
            }
        }
        private int frameCounter = 0;
        public static bool dandukeAlive = false;

      
      
        public override void OnKill()
        {
            NPC.SetEventFlagCleared(ref DownedBossSystem.DownedDuke, -1);
        }
        public override void ModifyNPCLoot(NPCLoot npcLoot)
        {
            npcLoot.Add(ItemDropRule.BossBag(ModContent.ItemType<DandukeBossBag>()));
            npcLoot.Add(ItemDropRule.MasterModeCommonDrop(ModContent.ItemType<DandukeRelic>()));
            npcLoot.Add(ItemDropRule.Common(ModContent.ItemType<DandukeTrophy>(), 10));
            npcLoot.Add(ItemDropRule.OneFromOptions(1, ModContent.ItemType<WindSong>(), ModContent.ItemType<DesertDandelion>(), ModContent.ItemType<Petal>(), ModContent.ItemType<BombingStaff>()));

        }
        private bool stage2;
       
        private TelegraphLine seedTelegraph;
      
        private Vector2 seedDir;
        
        public override void AI()
        {
            Main.windSpeedCurrent = 0.8f;
            dandukeAlive = true;
            Player player = Main.player[NPC.target];
            if (player.dead)
            {
                NPC.velocity.Y -= 0.1f;
                NPC.EncourageDespawn(10);
                return;
            }

            if (++frameCounter >= 5 && !stage2)
            {
                frameCounter = 0;
                NPC.frame.Y += NPC.frame.Height;
                if (NPC.frame.Y >= NPC.frame.Height * 3)
                {
                    NPC.frame.Y = 0;
                }
            }
            if (++frameCounter >= 5 && stage2)
            {
                frameCounter = 0;
                NPC.frame.Y += NPC.frame.Height;
                if (NPC.frame.Y >= NPC.frame.Height * 6)
                {
                    NPC.frame.Y = NPC.frame.Height * 3;
                }
            }
            if (NPC.life <= (NPC.lifeMax / 2) && NPC.life != NPC.lifeMax)
            {
                stage2 = true;

            }

            switch (AI_State)
            {

                case (float)ActionState.Attack:
                    Attack();
                    break;
                case (float)ActionState.Attack2:
                    Attack2();
                    break;
                case (float)ActionState.Attack3:
                    Attack3();
                    break;
                case (float)ActionState.Attack4:
                    Attack4();
                    break;
                case (float)ActionState.Attack5:
                    Attack5();
                    break;
                case (float)ActionState.Attack6:
                    Attack6();
                    break;
                case (float)ActionState.Attack7:
                    Attack7();
                    break;


            }
            if (AI_State != (float)ActionState.Attack6 && NPC.Center.Distance(player.Center) > 500)
            {
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                //Main.NewText("Get back here!", 176, 224, 230);
                NPC.Center = player.Center + new Vector2(0, -100) + new Vector2(Main.rand.Next(-50, 50), Main.rand.Next(-50, 50));
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
            }





        }
        public ref float AI_State => ref NPC.ai[0];
        public ref float AI_Timer => ref NPC.ai[1];
        private enum ActionState
        {
            Attack,
            Attack2,
            Attack3,
            Attack4,
            Attack5,
            Attack6,
            Attack7,
        }
        private enum Frame
        {
            Idle1,
            Idle2,
            Idle3,
            Idle4,
            Idle5,
            Idle6,
            
        }
        private void Attack()
        {
            AI_Timer++;
            Player player = Main.player[NPC.target];
            if(AI_Timer == 60)
            {
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, (player.Center - NPC.Center) / NPC.Center.Distance(player.Center) * 10, ModContent.ProjectileType<Dandelion>(), 28, 0, 255, 0, 0);
                AI_State = (float)ActionState.Attack2;
                AI_Timer = 0;

            }

        }
        private void Attack2()
        {
            AI_Timer++;
            Player player = Main.player[NPC.target];
            if (AI_Timer == 180)
            {
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-10, -5), ModContent.ProjectileType<SeedBomb>(), 42, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-7.5f, -5), ModContent.ProjectileType<SeedBomb>(), 42, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-5, -5), ModContent.ProjectileType<SeedBomb>(), 42, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-2.5f, -5), ModContent.ProjectileType<SeedBomb>(), 42, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(0, -5), ModContent.ProjectileType<SeedBomb>(), 42, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(2.5f, -5), ModContent.ProjectileType<SeedBomb>(), 42, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(5, -5), ModContent.ProjectileType<SeedBomb>(), 42, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(7.5f, -5), ModContent.ProjectileType<SeedBomb>(), 42, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(10, -5), ModContent.ProjectileType<SeedBomb>(), 42, 0, 255, 0, 0); 
                AI_State = (float)ActionState.Attack3;
                AI_Timer = 0;

            }

        }
        private void Attack3()
        {
            AI_Timer++;
            Player player = Main.player[NPC.target];
            if (AI_Timer == 180)
            {
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(0, 10), ModContent.ProjectileType<Dandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(8, 8), ModContent.ProjectileType<Dandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-8, 8), ModContent.ProjectileType<Dandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(10, 0), ModContent.ProjectileType<Dandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-10, 0), ModContent.ProjectileType<Dandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(8, -8), ModContent.ProjectileType<Dandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-8, -8), ModContent.ProjectileType<Dandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(0, -10), ModContent.ProjectileType<Dandelion>(), 38, 0, 255, 0, 0);
                if (stage2)
                {
                    AI_State = (float)ActionState.Attack4;
                    AI_Timer = 0;
                }
                else if (!stage2)
                {
                    AI_State = (float)ActionState.Attack;
                    AI_Timer = 0;
                }
            
            }

             
        }
        private void Attack4()
        {
            AI_Timer++;
            Player player = Main.player[NPC.target];
            if (AI_Timer == 240)
            {

                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(0, 10), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(7, 7), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-7, 7), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(10, 0), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-10, 0), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(7, -7), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-7, -7), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(0, -10), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(5, 9), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(5, -9), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-5, 9), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-5, -9), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(9, 5), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(9, -5), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-9, 5), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(-9, -5), ModContent.ProjectileType<DangerousDandelion>(), 38, 0, 255, 0, 0);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                NPC.Center = player.Center + new Vector2(0, -100) + new Vector2(Main.rand.Next(-50, 50), Main.rand.Next(-50, 50));
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);
                Terraria.Dust.NewDust(NPC.position, 30, 38, DustID.AncientLight, 0, 0, 0, Color.White);


                AI_State = (float)ActionState.Attack5;
                AI_Timer = 0;
            }


        }
        private const float SweepDistance = 350f;
        private const float SweepAmplitude = 100f;
        private const float SweepSpeed = 0.07f;
        private float seedLockY;

        private const int AttackDuration = 720;                          // 12 seconds
        private const int ShotInterval = 180;                            // a bomb every 3 seconds
        private const int SeedWarnTicks = 90;                            // line is visible this long before each shot
        private const int SeedFrozenTicks = 12;                          // aim and height freeze this long before the shot
        private const int SeedTrackTicks = SeedWarnTicks - SeedFrozenTicks;   // line follows the player this long
        private void Attack5()
        {
            AI_Timer++;
            Player player = Main.player[NPC.target];

            // position inside the current 3-second cycle (0 = the tick a bomb fires)
            int cycle = (int)AI_Timer % ShotInterval;
            int warnAt = ShotInterval - SeedWarnTicks;      // line appears
            int lockAt = ShotInterval - SeedFrozenTicks;    // aim and height freeze

            // pick a side once, so the boss never sweeps through the player
            if (AI_Timer == 1)
                NPC.ai[2] = NPC.Center.X < player.Center.X ? -1f : 1f;
            float side = NPC.ai[2] == 0f ? 1f : NPC.ai[2];

            if (cycle == lockAt)
            {
                seedDir = (player.Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                seedLockY = NPC.Center.Y;
            }

            // Y follows the player, except in the frozen window up to and including the shot
            bool frozen = cycle >= lockAt || cycle == 0;
            float targetY = frozen ? seedLockY : player.Center.Y;

            float dist = SweepDistance + (float)Math.Sin(AI_Timer * SweepSpeed) * SweepAmplitude;
            Vector2 sweepTarget = new Vector2(player.Center.X + side * dist, targetY);

            Vector2 delta = sweepTarget - NPC.Center;
            Vector2 move = new Vector2(delta.X * 0.15f, delta.Y * 0.3f);
            if (move.Length() > 20f)
                move = move.SafeNormalize(Vector2.Zero) * 20f;
            NPC.velocity = move;

            if (AI_Timer % 10 == 0)
                NPC.netUpdate = true;

            if (cycle == warnAt && !Main.dedServ)
            {
                TelegraphSystem.Follow(
                    () => NPC.Center,
                    () =>
                    {
                        Vector2 dir = (Main.player[NPC.target].Center - NPC.Center).SafeNormalize(Vector2.UnitX);
                        return TelegraphSystem.RayToTile(NPC.Center + dir * 24f, dir, 1000f);
                    },
                    duration: SeedWarnTicks + 6,
                    color: new Color(255, 210, 90, 0),
                    width: 4f,
                    lockAfter: SeedTrackTicks);
            }

            if (cycle == 0 && Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, seedDir * 30f,
                    ModContent.ProjectileType<SuperSeedBomb>(), 38, 0, 255, 0, 0);

            if (AI_Timer >= AttackDuration)
            {
                NPC.velocity = Vector2.Zero;
                AI_Timer = 0;
                AI_State = (float)ActionState.Attack6;
            }
        }
        private const int SixBrakeTicks = 15;      
        private const int SixRetreatTicks = 45;        
        private const int SixRiseTicks = 40;         
        private const float SixRiseHeight = 280f;     
        private const float SixStartOffset = 650f;  
        private const int SixDashTicks = 105;
        private const float SixDashSpeed = 18f;
        private const int SixDropInterval = 10;
        private const int SixWarnTicks = 40;
        private const int SixReturnTicks = 45;
        private const int SixBombDamage = 60;
        private const float SixBombSpeed = 6f;
        private Vector2 sixRetreatPos;   // where he flies to before rising (locked)
        private float sixDir;            // dash direction, locked when the dash starts
        private float sixY;              // height held during the dash

        private void Attack6()
        {
            AI_Timer++;
            int t = (int)AI_Timer;
            Player player = Main.player[NPC.target];

            int brakeEnd = SixBrakeTicks;
            int retreatEnd = brakeEnd + SixRetreatTicks;
            int riseEnd = retreatEnd + SixRiseTicks;     // dash starts after this
            int dashEnd = riseEnd + SixDashTicks;
            int endTime = dashEnd + SixReturnTicks;

            if (t <= brakeEnd)
            {
                // 1) stop
                NPC.velocity *= 0.8f;
            }
            else if (t <= retreatEnd)
            {
                // 2) fly away from the player, to the side the player is FACING
                if (t == brakeEnd + 1)
                {
                    float facing = player.direction >= 0 ? 1f : -1f;
                    sixRetreatPos = new Vector2(player.Center.X + facing * SixStartOffset, player.Center.Y);
                }

                Vector2 move = (sixRetreatPos - NPC.Center) * 0.12f;
                if (move.Length() > 24f)
                    move = move.SafeNormalize(Vector2.Zero) * 24f;
                NPC.velocity = move;
            }
            else if (t <= riseEnd)
            {
                // 3) go up from the start spot
                Vector2 target = sixRetreatPos + new Vector2(0f, -SixRiseHeight);
                Vector2 move = (target - NPC.Center) * 0.12f;
                if (move.Length() > 20f)
                    move = move.SafeNormalize(Vector2.Zero) * 20f;
                NPC.velocity = move;
            }
            else if (t <= dashEnd)
            {
                // 4) dash back across the player's side, dropping bombs
                int dd = t - riseEnd - 1;
                if (dd == 0)
                {
                    // he's on the side the player faces, so dash toward the player and past them
                    sixDir = NPC.Center.X <= player.Center.X ? 1f : -1f;
                    sixY = NPC.Center.Y;
                }

                NPC.velocity = new Vector2(sixDir * SixDashSpeed, (sixY - NPC.Center.Y) * 0.3f);

                if (!Main.dedServ && dd % SixDropInterval == 0 && dd + SixWarnTicks <= SixDashTicks - 1)
                {
                    float x = NPC.Center.X + sixDir * SixDashSpeed * SixWarnTicks;
                    Vector2 top = new Vector2(x, NPC.Center.Y + 24f);
                    Vector2 bottom = TelegraphSystem.RayToTile(top, Vector2.UnitY, 1400f);
                    TelegraphSystem.Create(top, bottom, SixWarnTicks + 10, new Color(255, 210, 90, 0), 4f);
                }

                int drop = dd - SixWarnTicks;
                if (drop >= 0 && drop % SixDropInterval == 0 && Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Projectile.NewProjectile(NPC.InheritSource(NPC), NPC.Center, new Vector2(0f, SixBombSpeed),
                        ModContent.ProjectileType<SuperSeedBomb>(), SixBombDamage, 0, 255, 0, 0);
                }
            }
            else
            {
                // 5) return to above the player
                Vector2 target = player.Center + new Vector2(0f, -150f);
                Vector2 move = (target - NPC.Center) * 0.1f;
                if (move.Length() > 24f)
                    move = move.SafeNormalize(Vector2.Zero) * 24f;
                NPC.velocity = move;
            }

            if (t % 10 == 0)
                NPC.netUpdate = true;

            if (t >= endTime)
            {
                NPC.velocity = Vector2.Zero;
                AI_Timer = 0;
                AI_State = (float)ActionState.Attack7;
            }
        }
        private void Attack7()
        {
            Vector2 direction = Main.player[NPC.target].Center - NPC.Center;
            direction.Normalize();
            direction *= 6f;
            const int AmountOfProjectiles = 3;
            AI_Timer++;
            if (AI_Timer == 121)
            {
                for (int i = 0; i < AmountOfProjectiles; ++i)
                {
                    Projectile.NewProjectileDirect(NPC.GetSource_FromAI(), NPC.Center, direction.RotatedByRandom(MathHelper.Pi / 4) * Main.rand.NextFloat(0.5f, 1f), ModContent.ProjectileType<DangerousDandelion>(), 40 / 3, 1, Main.myPlayer, 0, 0);
                }
            }
            if (AI_Timer == 241)
            {
                for (int i = 0; i < AmountOfProjectiles; ++i)
                {
                    Projectile.NewProjectileDirect(NPC.GetSource_FromAI(), NPC.Center, direction.RotatedByRandom(MathHelper.Pi / 4) * Main.rand.NextFloat(0.5f, 1f), ModContent.ProjectileType<DangerousDandelion>(), 40 / 3, 1, Main.myPlayer, 0, 0);
                }
                AI_Timer = 0;
                AI_State = (float)ActionState.Attack5;
            }
        }
    }
}


    

