using Microsoft.Xna.Framework;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using ReConquest.Subworlds;
using SubworldLibrary;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Assets.Particles
{
    public class BarrierMistBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/circle_05";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
        }

        public override void Update(ref ParticleInfo info)
        {
            float life = info.Time / (float)info.Duration;
            float age = 1f - life;

            float fadeIn = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / 0.35f, 0f, 1f));
            float fadeOut = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(life / 0.65f, 0f, 1f));

            info.Color = info.InitialColor * (fadeIn * fadeOut);
            info.Scale = info.InitialScale * MathHelper.Lerp(0.8f, 1.1f, age);
            info.Time--;
        }
    }

    public class BarrierSparkBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/flare_01";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
        }

        public override void Update(ref ParticleInfo info)
        {
            float life = info.Time / (float)info.Duration;
            float age = 1f - life;

            float fadeIn = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / 0.15f, 0f, 1f));
            float fadeOut = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(life / 0.5f, 0f, 1f));

            if (BarrierParticles.ManualMove)
                info.Position += info.Velocity;

            info.Color = info.InitialColor * (fadeIn * fadeOut);
            info.Scale = info.InitialScale * MathHelper.Lerp(1f, 0.4f, age);
            info.Time--;
        }
    }

    public class BarrierParticles : ModSystem
    {
        public const bool ManualMove = true;

        private const bool ScaleIsPixels = true;
        private const float TextureSize = 128f;
        private const float MaxDistance = 1500f;

        private static readonly Color MistColor = new Color(255, 110, 40, 0);
        private static readonly Color SparkColor = new Color(255, 200, 130, 0);

        private static ParticleBuffer<BarrierMistBehavior> mist;
        private static ParticleBuffer<BarrierSparkBehavior> sparks;

        public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ;

        public override void OnModLoad()
        {
            mist = new(512);
            sparks = new(256);

            ParticleManagerV3.RegisterUpdatable(mist);
            ParticleManagerV3.RegisterUpdatable(sparks);

            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, mist);
            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, sparks);
        }

        private static float S(float px) => ScaleIsPixels ? px : px / TextureSize;

        public override void PostUpdateEverything()
        {
            if (Main.dedServ || Main.gamePaused || mist == null || !SubworldSystem.IsActive<DesertTemple>())
                return;

            foreach (TileBarrier b in TileBarrierSystem.All)
            {
                if (!b.Active)
                    continue;

                Rectangle area = b.WorldArea;
                if (Vector2.Distance(Main.LocalPlayer.Center, area.Center.ToVector2()) > MaxDistance)
                    continue;

                int mistCount = 1 + area.Width * area.Height / 6000;
                for (int i = 0; i < mistCount; i++)
                {
                    Vector2 pos = RandomPoint(area);
                    float size = Main.rand.NextFloat(36f, 60f);
                    mist.Create(new ParticleInfo(pos.ToNumerics(), System.Numerics.Vector2.Zero, 0f,
                        new Vector2(S(size)).ToNumerics(), MistColor * Main.rand.NextFloat(0.16f, 0.28f), Main.rand.Next(20, 30)));
                }

                if (Main.GameUpdateCount % 3 == 0)
                {
                    Vector2 pos = RandomPoint(area);
                    Vector2 vel = new Vector2(Main.rand.NextFloat(-0.25f, 0.25f), Main.rand.NextFloat(-1.2f, -0.4f));
                    float size = Main.rand.NextFloat(14f, 26f);
                    sparks.Create(new ParticleInfo(pos.ToNumerics(), vel.ToNumerics(), Main.rand.NextFloat(MathHelper.TwoPi),
                        new Vector2(S(size)).ToNumerics(), SparkColor * Main.rand.NextFloat(0.5f, 0.9f), Main.rand.Next(40, 65)));
                }
            }
        }

        private static Vector2 RandomPoint(Rectangle area)
        {
            return new Vector2(Main.rand.NextFloat(area.Left, area.Right), Main.rand.NextFloat(area.Top, area.Bottom));
        }
    }
}
