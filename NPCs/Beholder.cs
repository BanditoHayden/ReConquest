using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Assets.Common;
using ReConquest.Assets.Particles;
using ReConquest.Buffs;
using System;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Bestiary;
using Terraria.ID;
using Terraria.ModLoader;
using static ReConquest.Biomes.BeastiaryFakeBiomes;



namespace ReConquest.NPCs
{
    public class Beholder : ModNPC
    {
        private enum AIState { Hover = 0, Rays = 1, Gaze = 2, Shield = 3, Exposed = 4, Teleport = 5 }

        private AIState State
        {
            get => (AIState)(int)NPC.ai[0];
            set => NPC.ai[0] = (int)value;
        }

        private ref float Timer => ref NPC.ai[1];
        private ref float Cycle => ref NPC.ai[2];
        private int rayA = 0;
        private int rayB = -1;
        private int side = 1;
        private Vector2 gazeAim = Vector2.UnitX;

        private int rayC = -1;                      
        private Vector2 rayAim = Vector2.UnitX;    
        private AIState lastState = AIState.Hover;  

        private int lastPhase = 0;

        private const int RayTelegraph = 45;
        private const int RayRecover = 30;
        private const int RayLockTick = RayTelegraph - 12;  
        private const int GazeTelegraph = 50;
        private const int GazeActive = 70;
        private const int GazeEnd = GazeTelegraph + GazeActive + 20;
        private const float GazeRange = 550f;
        private const float GazeHalfAngle = 0.45f;

        private const int ShieldTime = 150;
        private const int ExposedTime = 220;
        private const int FadeTicks = 32;

        private int Phase => NPC.life > NPC.lifeMax * 0.66f ? 0 : NPC.life > NPC.lifeMax * 0.33f ? 1 : 2;
        private int HoverTime => Math.Max(35, 75 - Phase * 15);

        private const float EyeOffsetX = 41f;
        private const float EyeOffsetY = 5f;

        private Vector2 EyePos =>
            NPC.Center + new Vector2(EyeOffsetX * NPC.spriteDirection, EyeOffsetY).RotatedBy(NPC.rotation);

        public override void SetStaticDefaults()
        {
            Main.npcFrameCount[Type] = 12;
            NPCID.Sets.NPCBestiaryDrawModifiers drawModifiers = new NPCID.Sets.NPCBestiaryDrawModifiers(0)
            {
                Velocity = 1f,
                Direction = -1

            };
            NPCID.Sets.NPCBestiaryDrawOffset.Add(Type, drawModifiers);
        }

        public override void SetDefaults()
        {
            NPC.width = 90;
            NPC.height = 90;
            NPC.aiStyle = -1;
            NPC.lifeMax = 4200;
            NPC.damage = 38;
            NPC.defense = 18;
            NPC.knockBackResist = 0f;
            NPC.noGravity = true;
            NPC.noTileCollide = true;
            NPC.npcSlots = 4f;
            NPC.value = Item.buyPrice(gold: 2);
            NPC.HitSound = SoundID.NPCHit1;
            NPC.DeathSound = SoundID.NPCDeath1;
        }

        public override void SetBestiary(BestiaryDatabase database, BestiaryEntry bestiaryEntry)
        {
            bestiaryEntry.Info.AddRange(new IBestiaryInfoElement[] {
                ModContent.GetInstance<AnubisBiome>().ModBiomeBestiaryInfoElement,
                new FlavorTextBestiaryInfoElement("wadap"),
            });
        }

        public override void SendExtraAI(BinaryWriter writer)
        {
            writer.Write(rayA);
            writer.Write(rayB);
            writer.Write(side);
            writer.Write(gazeAim.X);
            writer.Write(gazeAim.Y);
            writer.Write(rayC);
            writer.Write(rayAim.X);
            writer.Write(rayAim.Y);
        }

        public override void ReceiveExtraAI(BinaryReader reader)
        {
            rayA = reader.ReadInt32();
            rayB = reader.ReadInt32();
            side = reader.ReadInt32();
            gazeAim = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            rayC = reader.ReadInt32();
            rayAim = new Vector2(reader.ReadSingle(), reader.ReadSingle());
        }

        public override void AI()
        {
            NPC.dontTakeDamage = false;
            NPC.defense = NPC.defDefense;

            NPC.TargetClosest(true);
            Player t = Main.player[NPC.target];

            if (!t.active || t.dead)
            {
                NPC.velocity.Y -= 0.15f;
                NPC.EncourageDespawn(60);
                return;
            }

            bool server = Main.netMode != NetmodeID.MultiplayerClient;

            int phase = Phase;
            if (phase > lastPhase)
            {
                PhaseCue();
                lastPhase = phase;
            }

            if (State != lastState)
            {
                OnEnterState(t);
                lastState = State;
            }

            if (State != AIState.Teleport && NPC.alpha > 0)
                NPC.alpha = Math.Max(0, NPC.alpha - 8);

            NPC.spriteDirection = t.Center.X > NPC.Center.X ? 1 : -1;
            NPC.rotation = NPC.velocity.X * 0.02f;

            Timer++;

            switch (State)
            {
                case AIState.Hover: DoHover(t, server); break;
                case AIState.Rays: DoRays(t, server); break;
                case AIState.Gaze: DoGaze(t, server); break;
                case AIState.Shield: DoShield(t, server); break;
                case AIState.Exposed: DoExposed(t, server); break;
                case AIState.Teleport: DoTeleport(t, server); break;
            }

            Lighting.AddLight(NPC.Center, 0.5f, 0.2f, 0.6f);
        }

        private void SetState(AIState s)
        {
            State = s;
            Timer = 0;
            NPC.netUpdate = true;
        }

        private void Drift(Player t, float speedMul)
        {
            Vector2 desired = t.Center + new Vector2(side * 300f, -170f + (float)Math.Sin(Main.GameUpdateCount * 0.04f) * 25f);
            Vector2 want = (desired - NPC.Center) * 0.05f;
            float max = (7f + Phase * 1.5f) * speedMul;
            if (want.Length() > max)
                want = Vector2.Normalize(want) * max;
            NPC.velocity = Vector2.Lerp(NPC.velocity, want, 0.07f);
        }

        // ---------- Hover ----------
        private void DoHover(Player t, bool server)
        {
            Drift(t, 1f);

            if (Timer < HoverTime || !server)
                return;

            int step = (int)Cycle % 4;
            Cycle++;

            if (step == 3)
            {
                SetState(AIState.Shield);
            }
            else if (step == 2)
            {
                gazeAim = (t.Center - EyePos).SafeNormalize(Vector2.UnitX);
                SetState(AIState.Gaze);
            }
            else
            {
                rayA = Main.rand.Next(5);
                rayB = Phase >= 1 ? (rayA + 1 + Main.rand.Next(4)) % 5 : -1;   // always different from rayA
                rayC = Phase >= 2 ? Main.rand.Next(5) : -1;
                SetState(AIState.Rays);
            }
        }

        // ---------- Rays ----------
        private void DoRays(Player t, bool server)
        {
            NPC.velocity *= 0.92f;
            Vector2 dir = (t.Center - EyePos).SafeNormalize(Vector2.UnitX);

            if (Timer < RayTelegraph)
                SetOutline(BeholderRay.RayColors[rayA]);

            // the server tracks the player, then freezes the aim a few ticks before firing
            if (server)
            {
                if (Timer < RayLockTick)
                    rayAim = dir;
                else if (Timer == RayLockTick)
                    NPC.netUpdate = true;   // sync the locked aim
            }

            if (Timer == RayTelegraph && server)
            {
                FireRay(rayA, rayAim);
                if (rayB >= 0)
                    FireRay(rayB, rayAim.RotatedBy(0.3f));
                if (rayC >= 0)
                    FireRay(rayC, rayAim.RotatedBy(-0.3f));
            }

            if (Timer >= RayTelegraph + RayRecover && server)
            {
                side = -side;
                SetState(AIState.Hover);
            }
        }

        private void DoGaze(Player t, bool server)
        {
            NPC.velocity *= 0.9f;
            float aim = gazeAim.ToRotation();

            if (Timer < GazeTelegraph)
            {
                SetOutline(Color.Yellow);  
            }
            else if (Timer < GazeTelegraph + GazeActive)
            {
                SetOutline(Color.Red);
                if (!Main.dedServ)
                {
                    // filled cone
                    for (int i = 0; i < 3; i++)
                    {
                        float a = aim + Main.rand.NextFloat(-GazeHalfAngle, GazeHalfAngle);
                        Spark(EyePos + Vector2.UnitX.RotatedBy(a) * Main.rand.NextFloat(40f, GazeRange), new Color(255, 120, 60), 1.2f);
                    }

                    Player lp = Main.LocalPlayer;
                    if (lp.active && !lp.dead)
                    {
                        Vector2 to = lp.Center - EyePos;
                        bool inRange = to.Length() < GazeRange;
                        bool inCone = Math.Abs(MathHelper.WrapAngle(to.ToRotation() - aim)) < GazeHalfAngle;
                        if (inRange && inCone && Collision.CanHitLine(EyePos, 1, 1, lp.Center, 1, 1))
                            lp.AddBuff(BuffID.Stoned, 270   );   
                    }
                }
            }

            if (Timer >= GazeEnd && server)
            {
                side = -side;
                SetState(AIState.Hover);
            }
        }

        private void DoShield(Player t, bool server)
        {
            NPC.dontTakeDamage = true;
            NPC.velocity *= 0.9f;
            SetOutline(new Color(120, 220, 255));

            if (!Main.dedServ)
            {
                float breathe = 1f + 0.06f * (float)Math.Sin(Main.GameUpdateCount * 0.15f);
                ShieldParticles.Glow(NPC.Center, 230f * breathe, new Color(20, 55, 70, 0));

                if (Timer % 30 == 1)
                    ShieldParticles.Pulse(NPC.Center, 420f, new Color(60, 150, 190, 0), 30);
            }

            if (Timer == 1 && server && Phase >= 1)
            {
                for (int i = 0; i < 2; i++)
                    NPC.NewNPC(NPC.GetSource_FromAI(), (int)NPC.Center.X, (int)NPC.Center.Y, NPCID.ServantofCthulhu);
            }

            if (Timer > 20 && Timer % 25 == 0 && server)
            {
                int n = 6 + Phase * 2;
                float off = Timer * 0.05f;
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = Vector2.UnitX.RotatedBy(off + MathHelper.TwoPi * i / n);
                    FireRay(Main.rand.Next(5), d, 6f);
                }
            }

            if (Timer >= ShieldTime && server)
                SetState(AIState.Exposed);
        }

        private void DoExposed(Player t, bool server)
        {
            NPC.defense = 0;
            Drift(t, 0.5f);
            SetOutline(new Color(255, 80, 80));

            if (!Main.dedServ && Main.rand.NextBool(2))
                Spark(NPC.Center + Main.rand.NextVector2Circular(40f, 40f), new Color(255, 100, 100), 1f);

            if (Timer >= ExposedTime && server)
                SetState(AIState.Teleport);
        }

        private void DoTeleport(Player t, bool server)
        {
            NPC.dontTakeDamage = true;
            NPC.velocity *= 0.9f;

            if (Timer < FadeTicks)
            {
                NPC.alpha = Math.Min(255, NPC.alpha + 8);
                if (!Main.dedServ && Timer % 3 == 0)
                    Spark(NPC.Center + Main.rand.NextVector2Circular(50f, 50f), new Color(170, 80, 255), 1.2f);
            }
            else
            {
                if (Timer == FadeTicks && server)
                {
                    Vector2 off = Vector2.UnitX.RotatedBy(Main.rand.NextFloat(-2.4f, -0.7f)) * Main.rand.NextFloat(300f, 420f);
                    NPC.Center = t.Center + off;
                    NPC.velocity = Vector2.Zero;
                    NPC.netUpdate = true;
                }

                NPC.alpha = Math.Max(0, NPC.alpha - 8);
                if (!Main.dedServ && Timer % 3 == 0)
                    Spark(NPC.Center + Main.rand.NextVector2Circular(50f, 50f), new Color(170, 80, 255), 1.2f);
            }

            if (Timer >= FadeTicks * 2 && server)
            {
                side = -side;
                SetState(AIState.Hover);
            }
        }

        private void FireRay(int kind, Vector2 dir, float speed = -1f)
        {
            if (speed < 0f)
                speed = kind == BeholderRay.Disintegrate ? 15f : 9f;

            int dmg = kind == BeholderRay.Disintegrate
                ? NPC.GetAttackDamage_ForProjectiles(50f, 40f)
                : NPC.GetAttackDamage_ForProjectiles(26f, 20f);

            Projectile.NewProjectile(NPC.GetSource_FromAI(), EyePos + dir * 30f, dir * speed,
                ModContent.ProjectileType<BeholderRay>(), dmg, 0f, Main.myPlayer, kind);

            SoundEngine.PlaySound(SoundID.Item72, NPC.Center);
        }

        private void OnEnterState(Player t)
        {
            if (Main.dedServ)
                return;

            switch (State)
            {
                case AIState.Rays:
                    MakeRayLine(rayA, 0f);
                    if (rayB >= 0) MakeRayLine(rayB, 0.3f);
                    if (rayC >= 0) MakeRayLine(rayC, -0.3f);
                    break;

                case AIState.Gaze:
                    float aim = gazeAim.ToRotation();
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 edge = Vector2.UnitX.RotatedBy(aim + s * GazeHalfAngle) * GazeRange;
                        TelegraphLine line = TelegraphSystem.Follow(() => EyePos, () => EyePos + edge,
                            GazeTelegraph, new Color(255, 230, 120, 0), 3f);
                        line.Dashed = false;
                    }
                    break;
            }
        }
        private void MakeRayLine(int kind, float angleOffset)
        {
            Color c = BeholderRay.RayColors[kind];
            c.A = 0;
            float width = kind == BeholderRay.Disintegrate ? 5f : 3f;
            int targetIndex = NPC.target;

            TelegraphLine line = TelegraphSystem.Follow(
                () => EyePos,
                () => TelegraphSystem.RayToTile(EyePos,
                        (Main.player[targetIndex].Center - EyePos).RotatedBy(angleOffset), 900f),
                RayTelegraph, c, width, RayLockTick);
            line.Dashed = false;
        }

        private static void Spark(Vector2 pos, Color color, float scale)
        {
            Dust d = Dust.NewDustPerfect(pos, DustID.RainbowMk2, Vector2.Zero, 0, color, scale);
            d.noGravity = true;
            d.velocity *= 0.2f;
        }

        private void PhaseCue()
        {
            SoundEngine.PlaySound(SoundID.Item74, NPC.Center);
            if (Main.dedServ)
                return;
            for (int i = 0; i < 24; i++)
            {
                Vector2 v = Vector2.UnitX.RotatedBy(MathHelper.TwoPi * i / 24f) * 5f;
                Dust d = Dust.NewDustPerfect(NPC.Center, DustID.RainbowMk2, v, 0, Color.White, 1.4f);
                d.noGravity = true;
            }
        }
        private void SetOutline(Color color)
        {
            // npc dimensions need to be fixed first
        }

        public override void FindFrame(int frameHeight)
        {
            if (State == AIState.Shield)
                return;   

            int speed = State == AIState.Exposed ? 4 : 7;
            NPC.frameCounter++;
            if (NPC.frameCounter >= speed)
            {
                NPC.frameCounter = 0;
                NPC.frame.Y += frameHeight;
                if (NPC.frame.Y >= frameHeight * 12)
                    NPC.frame.Y = 0;
            }
        }

        public override Color? GetAlpha(Color drawColor)
        {
            Color c = drawColor;
            if (State == AIState.Exposed)
            {
                float pulse = 0.5f + 0.5f * (float)Math.Sin(Main.GameUpdateCount * 0.3f);
                c = Color.Lerp(drawColor, new Color(255, 110, 110), 0.4f + 0.3f * pulse);
            }
            else if (State == AIState.Shield)
            {
                c = Color.Lerp(drawColor, new Color(120, 220, 255), 0.5f);
            }
            return c * ((255 - NPC.alpha) / 255f);
        }

        public override void HitEffect(NPC.HitInfo hit)
        {
            if (Main.dedServ)
                return;
            for (int i = 0; i < 6; i++)
                Dust.NewDust(NPC.position, NPC.width, NPC.height, DustID.Blood, hit.HitDirection * 2f, -1f);
        }

    }
    public class BeholderRay : ModProjectile
    {
        public const int Lag = 0;
        public const int Slow = 1;
        public const int Disintegrate = 2;
        public const int Confuse = 3;
        public const int Dark = 4;

        public static readonly Color[] RayColors =
        {
            new Color(170, 80, 255),   
            new Color(170, 175, 195), 
            new Color(255, 50, 50),    
            new Color(255, 120, 200),  
            new Color(90, 60, 130),    
        };

        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.EyeLaser;

        private int Kind => Math.Clamp((int)Projectile.ai[0], 0, 4);

        public override void SetDefaults()
        {
            Projectile.width = 14;
            Projectile.height = 14;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 240;
            Projectile.tileCollide = true;
            Projectile.ignoreWater = true;
            Projectile.extraUpdates = 1;
            Projectile.aiStyle = -1;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();
            Color c = RayColors[Kind];
            Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);

            if (!Main.dedServ)
            {
                if (Projectile.localAI[0] == 0f)
                {
                    Projectile.localAI[0] = 1f;
                    BeholderRayParticles.Flare(Projectile.Center, c, 90f, 12);
                }

                if (Projectile.numUpdates == 0)
                    BeholderRayParticles.Bolt(Projectile.Center, dir, Kind == Disintegrate, c);
            }

            Lighting.AddLight(Projectile.Center, c.ToVector3() * 0.6f);
        }

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            switch (Kind)
            {
                case Lag: target.AddBuff(ModContent.BuffType<Lag>(), 180); break;
                case Slow: target.AddBuff(BuffID.Slow, 150); break;
                case Confuse: target.AddBuff(BuffID.Confused, 120); break;
                case Dark:
                    target.AddBuff(BuffID.Darkness, 240);
                    target.AddBuff(BuffID.Blackout, 90);
                    break;
            }
        }

        public override void OnKill(int timeLeft)
        {
            if (Main.dedServ)
                return;
            BeholderRayParticles.Flare(Projectile.Center, RayColors[Kind], 130f, 16);
        }

        public override bool PreDraw(ref Color lightColor) => false;   
    }
}
