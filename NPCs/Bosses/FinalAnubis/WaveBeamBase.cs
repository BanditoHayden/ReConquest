using Microsoft.Xna.Framework;
using ReConquest.Assets.Particles;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.NPCs.Bosses.Anubis
{
    public class WaveBeamBase : ModProjectile
    {
        public const int Flight = 28;
        public const int Charge = 36;

        public const int Hold = 110;
        private const int EndTicks = Flight + Charge + Hold;
        private const int ShrinkTicks = 20;

        private static readonly Color Purple = new Color(170, 110, 255, 0);
        private static readonly Color Gold = new Color(255, 215, 150, 0);
        private static readonly Color Flash = new Color(110, 160, 255);

        public override string Texture => "ReConquest/Assets/Textures/flare_01";

        private ref float FlightTicks => ref Projectile.ai[0];
        private ref float Timer => ref Projectile.ai[1];

        public override void SetDefaults()
        {
            Projectile.width = 40;
            Projectile.height = 40;
            Projectile.hostile = false;
            Projectile.friendly = false;
            Projectile.tileCollide = false;
            Projectile.penetrate = -1;
            Projectile.timeLeft = EndTicks + 120;
            Projectile.ignoreWater = true;
        }

        public override void AI()
        {
            Timer++;
            float t = Timer;
            float flight = FlightTicks > 0f ? FlightTicks : Flight;

            if (t < flight)
            {
                Projectile.rotation += 0.12f;
            }
            else
            {
                Projectile.velocity = Vector2.Zero;
                Projectile.rotation += 0.05f;
            }

            if (t == flight)
                OnArrive();

            if (!Main.dedServ)
                Visuals(t, flight);

            if (t >= EndTicks && Main.netMode != NetmodeID.MultiplayerClient)
                Projectile.Kill();
        }

        private void OnArrive()
        {
            Projectile.netUpdate = true;

            if (Main.dedServ)
                return;

            SoundEngine.PlaySound(SoundID.Item122, Projectile.Center);
            BeholderRayParticles.Flare(Projectile.Center, Flash, 220f, 12);
        }

        private void Visuals(float t, float flight)
        {
            float appear = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(t / 8f, 0f, 1f));
            float shrink = MathHelper.Clamp((EndTicks - t) / ShrinkTicks, 0f, 1f);
            float scale = appear * shrink;
            float pulse = 1f + 0.06f * (float)System.Math.Sin(t * 0.3f);

            float charge = 0f;
            if (t >= flight)
                charge = MathHelper.Clamp((t - flight) / Charge, 0f, 1f);

            WaveBeamParticles.Wave(Projectile.Center, 170f * scale * pulse * (1f + 0.15f * charge), Projectile.rotation, Purple * scale);
            WaveBeamParticles.Wave(Projectile.Center, 110f * scale * pulse, -Projectile.rotation * 1.8f, Gold * scale);

            Lighting.AddLight(Projectile.Center, 0.5f * scale, 0.35f * scale, 0.9f * scale);
        }

        public override bool PreDraw(ref Color lightColor)
        {
            return false;
        }
    }
}
