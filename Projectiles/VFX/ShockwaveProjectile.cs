using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Projectiles.vfx
{
    class ShockwaveProjectile : ModProjectile
    {
        public override string Texture => "Terraria/Images/Projectile_" + ProjectileID.WoodenArrowFriendly;

        private const string FilterName = "Shockwave";
        private const int DefaultLifetime = 180;
        private int lifetime;

        public override void SetDefaults()
        {
            Projectile.width = 2;
            Projectile.height = 2;
            Projectile.friendly = false;
            Projectile.hostile = false;
            Projectile.tileCollide = false;
            Projectile.ignoreWater = true;
            Projectile.penetrate = -1;
            Projectile.timeLeft = DefaultLifetime;
        }
        public override bool? CanDamage() => false;
        public override bool PreDraw(ref Color lightColor) => false;
        public override void AI()
        {
            if (Main.netMode == NetmodeID.Server)
                return;

            if (lifetime == 0)
            {
                lifetime = Projectile.ai[0] > 0 ? (int)Projectile.ai[0] : DefaultLifetime;
                Projectile.timeLeft = lifetime;
            }

            if (!Filters.Scene[FilterName].IsActive())
            {
                Filters.Scene.Activate(FilterName, Projectile.Center)
                    .GetShader()
                    .UseColor(1f, 20f, 15f) // ripple count, ripple size, ripple speed
                    .UseTargetPosition(Projectile.Center);
            }

            float life01 = 1f - Projectile.timeLeft / (float)lifetime;

            const float expandEnd = 0.4f;
            const float holdEnd = 0.6f;
            float targetRadius = 0.25f;  
            float rippleSize = 20f, rippleSpeed = 15f;
            float peakProgress = (targetRadius * targetRadius * rippleSize * MathHelper.Pi + MathHelper.Pi) / rippleSpeed;
            float progress;
            float strength;

            if (life01 < expandEnd)
            {
                float t = life01 / expandEnd;
                progress = peakProgress * (1f - (1f - t) * (1f - t));
                strength = 100f;
            }
            else if (life01 < holdEnd)
            {
                progress = peakProgress;
                strength = 100f;
            }
            else
            {
                float t = (life01 - holdEnd) / (1f - holdEnd);
                progress = peakProgress * (1f - t * t);
                strength = 100f * (1f - t * t * t); 
            }

            Filters.Scene[FilterName].GetShader()
                .UseTargetPosition(Projectile.Center)
                .UseProgress(progress)
                .UseOpacity(strength);
        }

        public override void OnKill(int timeLeft)
        {
            if (Main.netMode != NetmodeID.Server && Filters.Scene[FilterName].IsActive())
                Filters.Scene[FilterName].Deactivate();
        }
    }

}
