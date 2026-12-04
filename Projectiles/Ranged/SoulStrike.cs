using Microsoft.Xna.Framework;
using ReConquest.Assets.GUI.SkillTree;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Projectiles.Ranged
{
    /// <summary>
    /// A floating soul that picks the nearest enemy it can see and fires arrows at it.
    /// The soul itself deals no contact damage. Its arrows use the damage it was spawned with.
    /// </summary>
    public class SoulStrike : ModProjectile
    {
        public const int BaseDamage = 20;
        private static Item arrowLauncher;
        private static Item ArrowLauncher
        {
            get
            {
                if (arrowLauncher == null)
                {
                    arrowLauncher = new Item();
                    arrowLauncher.SetDefaults(ItemID.WoodenBow);
                }
                return arrowLauncher;
            }
        }
        public override void Unload() => arrowLauncher = null;
        private const float Range = 700f;         
        private const int FireDelay = 20;          
        private const float ArrowSpeed = 16f;
        private const float MaxSpeed = 18f;       
        private const float TeleportDistance = 1400f;   
        private const float HoverHeight = 70f;    

        private ref float FireTimer => ref Projectile.ai[0];
        private float aimAngle;     
        private float aimVelocity;


        public override void SetDefaults()
        {
            Projectile.width = 30;
            Projectile.height = 66;
            Projectile.friendly = false;        
            Projectile.hostile = false;
            Projectile.DamageType = DamageClass.Ranged;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = 2;            
        }

        public override void AI()
        {
            Player owner = Main.player[Projectile.owner];

            if (Projectile.owner == Main.myPlayer && (!owner.active || owner.dead || !owner.HasBuff<SoulStrikeBuff>()))
            {
                Projectile.Kill();
                return;
            }

            Projectile.timeLeft = 2;
            Projectile.damage = (int)owner.GetTotalDamage(DamageClass.Ranged).ApplyTo(BaseDamage);
            Projectile.CritChance = (int)owner.GetCritChance(DamageClass.Ranged);

            float bob = (float)Math.Sin(Main.GameUpdateCount * 0.05) * 6f;
            Vector2 idleSpot = owner.Center + new Vector2(0f, -HoverHeight + bob);
            Vector2 toIdle = idleSpot - Projectile.Center;

            if (toIdle.Length() > TeleportDistance)
            {
                Projectile.Center = idleSpot;
                Projectile.velocity = Vector2.Zero;
            }
            else
            {
                Vector2 desired = toIdle * 0.12f;
                if (desired.Length() > MaxSpeed)
                    desired = desired.SafeNormalize(Vector2.Zero) * MaxSpeed;
                Projectile.velocity = Vector2.Lerp(Projectile.velocity, desired, 0.2f);
            }

            NPC target = FindTarget();

            float desiredAngle = target != null
                ? (target.Center - Projectile.Center).ToRotation()
                : (owner.direction == 1 ? 0f : MathHelper.Pi);

            float diff = MathHelper.WrapAngle(desiredAngle - aimAngle);
            aimVelocity += diff * 0.012f;
            aimVelocity *= 0.75f;
            aimVelocity = MathHelper.Clamp(aimVelocity, -0.3f, 0.3f);
            aimAngle = MathHelper.WrapAngle(aimAngle + aimVelocity);

            if (Math.Cos(aimAngle) >= 0.0)
            {
                Projectile.spriteDirection = 1;
                Projectile.rotation = aimAngle;
            }
            else
            {
                Projectile.spriteDirection = -1;
                Projectile.rotation = aimAngle + MathHelper.Pi;
            }



            int fireDelay = owner.GetModPlayer<TreePlayer>().soulFrenzyTime > 0 ? FireDelay / 2 : FireDelay;

            if (FireTimer < fireDelay)
                FireTimer++;

            if (target != null && FireTimer >= fireDelay && Projectile.owner == Main.myPlayer)
            {
                FireTimer = 0;
                ShootArrow(target);
            }
            Lighting.AddLight(Projectile.Center, 0.2f, 0.5f, 0.7f);
            if (owner.GetModPlayer<TreePlayer>().soulFrenzyTime > 0)
                Lighting.AddLight(Projectile.Center, 0.8f, 0.2f, 0.2f);
            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                    DustID.DungeonSpirit, 0f, 0f, 100, default, 1f);
                d.noGravity = true;
                d.velocity *= 0.3f;
            }
        }

        private NPC FindTarget()
        {
            NPC best = null;
            bool bestMarked = false;
            float bestDist = Range;

            foreach (NPC npc in Main.ActiveNPCs)
            {
                if (!npc.CanBeChasedBy(this))
                    continue;

                float dist = Vector2.Distance(Projectile.Center, npc.Center);
                if (dist >= Range)
                    continue;

                if (!Collision.CanHit(Projectile.position, Projectile.width, Projectile.height,
                                      npc.position, npc.width, npc.height))
                    continue;

                bool marked = npc.GetGlobalNPC<TreeNPC>().huntersMarkTime > 0;

                if (best != null && bestMarked && !marked)
                    continue;
                if (best != null && marked == bestMarked && dist >= bestDist)
                    continue;

                best = npc;
                bestMarked = marked;
                bestDist = dist;
            }

            return best;
        }

        private void ShootArrow(NPC target)
        {
            Player owner = Main.player[Projectile.owner];

            Item ammo = owner.ChooseAmmo(ArrowLauncher);

            int arrowType = ProjectileID.WoodenArrowFriendly;
            int damage = Projectile.damage;
            float knockback = Projectile.knockBack;

            if (ammo != null && ammo.shoot > 0)
            {
                arrowType = ammo.shoot;
                damage += (int)owner.GetTotalDamage(DamageClass.Ranged).ApplyTo(ammo.damage);
                knockback += ammo.knockBack;
            }
            Vector2 spawnPos = Projectile.Center + Projectile.velocity;
            float travelTime = Vector2.Distance(spawnPos, target.Center) / ArrowSpeed;
            Vector2 aimPoint = target.Center + target.velocity * travelTime;
            Vector2 velocity = (aimPoint - spawnPos).SafeNormalize(Vector2.UnitX) * ArrowSpeed;

            int index = Projectile.NewProjectile(
                Projectile.GetSource_FromThis(),
                spawnPos,
                velocity,
                arrowType,
                damage,
                knockback,
                Projectile.owner);

            if (index >= 0 && index < Main.maxProjectiles)
            {
                Projectile arrow = Main.projectile[index];
                arrow.noDropItem = true;
                arrow.GetGlobalProjectile<TreeProjectile>().fromSoul = true;
                arrow.netUpdate = true;
            }

            SoundEngine.PlaySound(SoundID.Item5 with { Volume = 0.6f }, Projectile.Center);
        }
    }
    public class SoulStrikeBuff : ModBuff
    {
        public override void SetStaticDefaults()
        {
            Main.buffNoTimeDisplay[Type] = true;  
            Main.buffNoSave[Type] = true;          
        }
    }
}

