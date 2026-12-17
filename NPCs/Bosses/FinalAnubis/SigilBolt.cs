using Microsoft.Xna.Framework;
using ReConquest.Assets.Particles;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.NPCs.Bosses.Anubis
{
    public class SigilBolt : ModProjectile
    {
        private const float Length = 220f;
        private const float Width = 22f;

        private static readonly Color Core = new Color(170, 100, 255, 0);
        private static readonly Color Arc = new Color(255, 225, 170, 0);
        private static readonly Color Smoke = new Color(80, 45, 160, 0);
        private static readonly Color Flash = new Color(110, 160, 255);

        public override string Texture => "ReConquest/Assets/Textures/flare_01";

        public override void SetDefaults()
        {
            Projectile.width = 24;
            Projectile.height = 24;
            Projectile.hostile = true;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.penetrate = 1;
            Projectile.timeLeft = 240;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Projectile.rotation = Projectile.velocity.ToRotation();

            if (Main.dedServ)
                return;

            Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            SigilBoltParticles.Bolt(Projectile.Center, direction, Length, Width, Core, Arc);

            if (Projectile.timeLeft % 2 == 0)
                SigilBoltParticles.Smoke(Projectile.Center - direction * Main.rand.NextFloat(20f, Length * 0.6f) + Main.rand.NextVector2Circular(8f, 8f), Main.rand.NextFloat(60f, 100f), Smoke, 28);

            Lighting.AddLight(Projectile.Center, 0.5f, 0.3f, 0.9f);
        }

        public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
        {
            Vector2 direction = Projectile.velocity.SafeNormalize(Vector2.UnitX);
            float point = 0f;
            return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - direction * Length * 0.6f, Projectile.Center, 18f, ref point);
        }

        public override void OnKill(int timeLeft)
        {
            if (Main.dedServ)
                return;

            BeholderRayParticles.Flare(Projectile.Center, Flash, 160f, 12);
            for (int i = 0; i < 3; i++)
                SigilBoltParticles.Smoke(Projectile.Center + Main.rand.NextVector2Circular(14f, 14f), Main.rand.NextFloat(80f, 130f), Smoke, 30);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            return false;
        }
    }
}
