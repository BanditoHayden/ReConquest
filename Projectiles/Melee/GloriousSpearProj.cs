using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Projectiles.Melee
{
    public class GloriousSpearProj : ModProjectile
    {
        private const int ChargeTime = 45;              
        private const float PullBackDistance = 45f;    
        private const int BurstTime = 18;              
        private const int BurstExtendTime = 6;         
        private const float BurstRange = 400f;        
        private const float BurstDamageMultiplier = 3.5f;
        private const float TipOffset = 0f;           

        protected virtual float HoldoutRangeMin => 89f;     
        protected virtual float HoldoutRangeMax => 170f;   

        private enum State { Charging, Thrust }
        private ref float AI_State => ref Projectile.ai[0];
        private ref float AI_Timer => ref Projectile.ai[1];
        private ref float AI_Charged => ref Projectile.ai[2];   

        public override void SetDefaults()
        {
            Projectile.CloneDefaults(ProjectileID.Spear);
            Projectile.usesLocalNPCImmunity = true;
            Projectile.localNPCHitCooldown = 10;
        }

        public override bool PreAI()
        {
            Player player = Main.player[Projectile.owner];
            bool owner = Projectile.owner == Main.myPlayer;

            if (owner && (!player.active || player.dead || player.CCed || player.noItems))
            {
                Projectile.Kill();
                return false;
            }

            player.heldProj = Projectile.whoAmI;
            Projectile.timeLeft = 2;          
            player.itemTime = 2;              
            player.itemAnimation = 2;

            if (Projectile.velocity.LengthSquared() > 0.0001f)
                Projectile.velocity.Normalize();
            else
                Projectile.velocity = Vector2.UnitX * player.direction;

            int dir = Projectile.velocity.X >= 0f ? 1 : -1;
            Projectile.direction = Projectile.spriteDirection = dir;
            if (owner)
                player.ChangeDir(dir);

            float distance = AI_State == (float)State.Charging
                ? Charging(player, owner)
                : Thrusting(player, owner);

            if (!Projectile.active)
                return false;

            Projectile.Center = player.MountedCenter + Projectile.velocity * distance;
            Projectile.rotation = Projectile.velocity.ToRotation()
                + MathHelper.ToRadians(Projectile.spriteDirection == -1 ? 45f : 135f);
            return false;
        }

        private float Charging(Player player, bool owner)
        {
            if (owner)
            {
                Vector2 aim = (Main.MouseWorld - player.MountedCenter).SafeNormalize(Vector2.UnitX * player.direction);
                if (Vector2.Dot(aim, Projectile.velocity) < 0.99f)
                    Projectile.netUpdate = true;
                Projectile.velocity = aim;
            }

            float charge = MathHelper.Clamp(AI_Timer / ChargeTime, 0f, 1f);
            float distance = MathHelper.Lerp(HoldoutRangeMin, PullBackDistance, MathHelper.SmoothStep(0f, 1f, charge));

            if (owner && !player.channel)
            {
                Release(player);
                return distance;
            }

            if (AI_Timer < ChargeTime)
            {
                AI_Timer++;
                if (AI_Timer >= ChargeTime)
                    FullChargeEffects();
            }
            else
            {
                distance += Main.rand.NextFloat(-1.5f, 1.5f);   
            }

            if (!Main.dedServ && charge > 0.3f && Main.rand.NextBool(4))
            {
                Vector2 tip = Projectile.Center + Projectile.velocity * TipOffset;
                Vector2 start = tip + Main.rand.NextVector2CircularEdge(50f, 50f) * (1.2f - charge * 0.5f);
                Dust d = Dust.NewDustPerfect(start, DustID.GoldFlame, (tip - start) * 0.1f, 0, default, 1f);
                d.noGravity = true;
            }
            return distance;
        }

        private void Release(Player player)
        {
            bool charged = AI_Timer >= ChargeTime;
            AI_Charged = charged ? 1f : 0f;
            AI_State = (float)State.Thrust;
            AI_Timer = 0;

            if (charged)
            {
                Projectile.localNPCHitCooldown = -1;   
                
            }
            Projectile.netUpdate = true;
        }

        private float Thrusting(Player player, bool owner)
        {
            bool charged = AI_Charged == 1f;
            int duration = charged ? BurstTime : System.Math.Max(12, player.itemAnimationMax);
            float start = charged ? PullBackDistance : HoldoutRangeMin;
            float end = charged ? BurstRange : HoldoutRangeMax;

            if (AI_Timer == 0 && charged && !Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item71, Projectile.Center);

           
            float t = AI_Timer / duration;
            float extendFrac = charged ? BurstExtendTime / (float)duration : 0.5f;
            float progress = t < extendFrac ? t / extendFrac : 1f - (t - extendFrac) / (1f - extendFrac);
            float distance = MathHelper.SmoothStep(start, end, MathHelper.Clamp(progress, 0f, 1f));

            if (charged && !Main.dedServ && t < extendFrac + 0.2f)
            {
                Dust d = Dust.NewDustPerfect(Projectile.Center + Projectile.velocity * TipOffset,
                    DustID.GoldFlame, Projectile.velocity * 2f + Main.rand.NextVector2Circular(2f, 2f), 0, default, 1.4f);
                d.noGravity = true;
            }

            AI_Timer++;
            if (AI_Timer >= duration && owner)
                Projectile.Kill();

            return distance;
        }

        private void FullChargeEffects()
        {
            if (Main.dedServ) return;
            SoundEngine.PlaySound(SoundID.Item29 with { Pitch = 0.3f }, Projectile.Center);
            for (int i = 0; i < 16; i++)
            {
                Vector2 v = (i / 16f * MathHelper.TwoPi).ToRotationVector2() * 3f;
                Dust d = Dust.NewDustPerfect(Projectile.Center, DustID.GoldFlame, v, 0, default, 1.3f);
                d.noGravity = true;
            }
        }

        private const float HeadLength = 60f;
        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            if (AI_State != (float)State.Thrust)
                return null;

            Player player = Main.player[Projectile.owner];
            Vector2 tip = Projectile.Center;
            Vector2 from = AI_Charged == 1f ? player.MountedCenter : tip - Projectile.velocity * HeadLength;

            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(),
                from, tip, 24f * Projectile.scale, ref point);
        }
        public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
        {
            if (AI_Charged == 1f)
            {
                modifiers.SourceDamage *= BurstDamageMultiplier;
                modifiers.Knockback *= 1.5f;
            }
        }

        public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
        {
            var settings = new ParticleOrchestraSettings
            {
                PositionInWorld = target.Center,
                MovementVector = Projectile.velocity
            };
            ParticleOrchestrator.RequestParticleSpawn(clientOnly: false, ParticleOrchestraType.Excalibur, settings);
        }

        private Asset<Texture2D> _texture;
        private Asset<Texture2D> _glowMask;
        private new Asset<Texture2D> Texture
        {
            get
            {
                if (_texture is null)
                {
                    _texture = ModContent.Request<Texture2D>("ReConquest/Projectiles/Melee/GloriousSpearProj");
                }

                return _texture;
            }
        }
        private Asset<Texture2D> GlowMask
        {
            get
            {
                if (_glowMask is null)
                {
                    _glowMask = ModContent.Request<Texture2D>("ReConquest/Projectiles/Melee/GloriousSpearProjGlowmask");
                }

                return _glowMask;
            }
        }
    }
}