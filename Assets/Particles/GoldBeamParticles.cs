using Microsoft.Xna.Framework;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Assets.Particles
{
    public class GoldBeamGlowBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/trace_06";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
        }

        public override void Update(ref ParticleInfo info)
        {
            float life = info.Time / (float)info.Duration;
            info.Color = info.InitialColor * life;
            info.Scale = info.InitialScale;
            info.Time--;
        }
    }

    public class GoldBeamCoreBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/trace_07";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
        }

        public override void Update(ref ParticleInfo info)
        {
            float life = info.Time / (float)info.Duration;
            info.Color = info.InitialColor * life;
            info.Scale = info.InitialScale;
            info.Time--;
        }
    }

    public class GoldBeamParticles : ModSystem
    {
        private const bool ScaleIsPixels = true;
        private const float TextureSize = 512f;
        private const float GlowBarFraction = 0.14f;
        private const float CoreBarFraction = 0.16f;
        private const float BarLengthFraction = 0.9f;

        private static readonly Color Gold = new Color(255, 200, 90, 0);
        private static readonly Color White = new Color(255, 250, 225, 0);

        private static ParticleBuffer<GoldBeamGlowBehavior> glow;
        private static ParticleBuffer<GoldBeamCoreBehavior> core;

        public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ;

        public override void OnModLoad()
        {
            glow = new(512);
            core = new(512);

            ParticleManagerV3.RegisterUpdatable(glow);
            ParticleManagerV3.RegisterUpdatable(core);

            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, glow);
            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, core);
        }

        private static float S(float px) => ScaleIsPixels ? px : px / TextureSize;

        public static void Beam(Vector2 head, Vector2 direction, float length, float glowWidth, float coreWidth, int duration = 2)
        {
            if (Main.dedServ || glow == null) return;

            float height = length / BarLengthFraction;
            Vector2 center = head - direction * (length * 0.5f);
            float rotation = direction.ToRotation() + MathHelper.PiOver2;

            glow.Create(new ParticleInfo(center.ToNumerics(), System.Numerics.Vector2.Zero, rotation,
                new Vector2(S(glowWidth / GlowBarFraction), S(height)).ToNumerics(), Gold, duration));

            core.Create(new ParticleInfo(center.ToNumerics(), System.Numerics.Vector2.Zero, rotation,
                new Vector2(S(coreWidth / CoreBarFraction), S(height)).ToNumerics(), White, duration));
        }
    }
}
