using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Assets.Particles;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Projectiles.Hostile
{
    public class FloralSpit : ModProjectile
    {
        public override void SetDefaults()
        {
            Projectile.width = 12;
            Projectile.height = 12;
            Projectile.hostile = true;
            Projectile.penetrate = 2;
            Projectile.timeLeft = 400;
            Projectile.aiStyle = ProjAIStyleID.Arrow;
            AIType = ProjectileID.WoodenArrowFriendly;

        }
        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            Projectile.penetrate--;
            if (Projectile.penetrate <= 0)
            {
                Projectile.Kill();
            }
            else
            {
                Collision.HitTiles(Projectile.position, Projectile.velocity, Projectile.width, Projectile.height);
                SoundEngine.PlaySound(SoundID.Item10, Projectile.position);
            }
            return false;

        }
    }
    public class FloralGlob : ModProjectile
    {
        public const float Gravity = 0.25f;   

        public override string Texture => "ReConquest/Projectiles/Hostile/FloralSpit";  

        private Vector2 lastVelocity;

        public override void SetDefaults()
        {
            Projectile.width = 16;
            Projectile.height = 16;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.aiStyle = -1;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 240;
            Projectile.tileCollide = true;
        }

        public override void AI()
        {
            Projectile.velocity.Y += Gravity;
            Projectile.rotation += 0.2f;

            if (Main.rand.NextBool(3))
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.JungleSpore, 0f, 0f, 100, default, 0.9f);
                d.noGravity = true;
                d.velocity *= 0.2f;
            }
        }

        public override bool OnTileCollide(Vector2 oldVelocity)
        {
            lastVelocity = oldVelocity;
            return true;   
        }

        public override void OnKill(int timeLeft)
        {
            SoundEngine.PlaySound(SoundID.Item17 with { Pitch = -0.5f, Volume = 0.8f }, Projectile.Center);

            for (int i = 0; i < 14; i++)
            {
                Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height, DustID.JungleSpore, 0f, 0f, 100, default, 1.2f);
                d.velocity = Main.rand.NextVector2Circular(3f, 3f) + new Vector2(0f, -1.5f);
                d.noGravity = true;
            }

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 spawn = Projectile.Center - lastVelocity.SafeNormalize(Vector2.UnitY) * 8f - Vector2.UnitY * 30f;
                Projectile.NewProjectile(Projectile.GetSource_Death(), spawn, Vector2.Zero,
                    ModContent.ProjectileType<FloralCloud>(), Math.Max(1, Projectile.damage / 2), 0f, Main.myPlayer);
            }
        }
    }

    public class FloralCloud : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;   

        private const int Lifetime = 300;    // 5 seconds
        private const float Radius = 44f;

        public override void SetDefaults()
        {
            Projectile.width = 88;
            Projectile.height = 88;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.aiStyle = -1;
            Projectile.penetrate = -1;
            Projectile.timeLeft = Lifetime;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Projectile.velocity = new Vector2(0f, -0.1f); 

            float fade = Utils.GetLerpValue(0f, 40f, Projectile.timeLeft, true);

            if (Main.rand.NextFloat() < 0.18f * fade)
            {
                Vector2 pos = Projectile.Center + Main.rand.NextVector2Circular(Radius * 0.7f, Radius * 0.7f);
                Vector2 vel = Main.rand.NextVector2Circular(0.12f, 0.12f) + new Vector2(0f, -0.08f);
                PoisonGasSystem.Puff(pos, vel, Main.rand.NextFloat(40f, 60f), Main.rand.Next(120, 161));
            }

            Lighting.AddLight(Projectile.Center, 0.05f * fade, 0.2f * fade, 0.05f * fade);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 c = Projectile.Center;
            Vector2 closest = Vector2.Clamp(c, targetHitbox.TopLeft(), targetHitbox.BottomRight());
            return Vector2.DistanceSquared(c, closest) < Radius * Radius;
        }

        public override bool CanHitPlayer(Player target) => Projectile.timeLeft > 20;

        public override void OnHitPlayer(Player target, Player.HurtInfo info)
        {
            target.AddBuff(BuffID.Poisoned, 240);
        }

        public override bool PreDraw(ref Color lightColor) => false;
    }
}
