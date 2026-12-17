using Microsoft.Xna.Framework;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Assets.Particles
{
    public class SigilBoltCoreBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/trace_01";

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

    public class SigilBoltArcBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/trace_04";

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

    public class SigilBoltSmokeBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/smoke_05";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
        }

        public override void Update(ref ParticleInfo info)
        {
            float life = info.Time / (float)info.Duration;
            float age = 1f - life;

            float fadeIn = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / 0.15f, 0f, 1f));
            info.Color = info.InitialColor * (fadeIn * life);
            info.Scale = info.InitialScale * MathHelper.Lerp(0.6f, 1.5f, age);
            info.Time--;
        }
    }

    public class SigilBoltParticles : ModSystem
    {
        private const bool ScaleIsPixels = true;
        private const float TextureSize = 512f;
        private const float SmokeTextureSize = 128f;
        private const float HeadOffset = 0.17f;

        private static ParticleBuffer<SigilBoltCoreBehavior> core;
        private static ParticleBuffer<SigilBoltArcBehavior> arc;
        private static ParticleBuffer<SigilBoltSmokeBehavior> smoke;

        public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ;

        public override void OnModLoad()
        {
            core = new(512);
            arc = new(512);
            smoke = new(512);

            ParticleManagerV3.RegisterUpdatable(core);
            ParticleManagerV3.RegisterUpdatable(arc);
            ParticleManagerV3.RegisterUpdatable(smoke);

            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, smoke);
            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, core);
            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, arc);
        }

        private static float S(float px, float texture) => ScaleIsPixels ? px : px / texture;

        public static void Bolt(Vector2 head, Vector2 direction, float length, float width, Color coreColor, Color arcColor)
        {
            if (Main.dedServ || core == null) return;

            float rotation = direction.ToRotation() + MathHelper.PiOver2;
            Vector2 center = head - direction * (length * HeadOffset);

            core.Create(new ParticleInfo(center.ToNumerics(), System.Numerics.Vector2.Zero, rotation,
                new Vector2(S(width * 5f, TextureSize), S(length, TextureSize)).ToNumerics(), coreColor, 3));

            float jitter = Main.rand.NextFloat(0.8f, 1.2f);
            arc.Create(new ParticleInfo(center.ToNumerics(), System.Numerics.Vector2.Zero, rotation,
                new Vector2(S(width * 4f * jitter, TextureSize), S(length * 0.9f, TextureSize)).ToNumerics(), arcColor, 2));
        }

        public static void Smoke(Vector2 position, float sizeInPixels, Color color, int duration)
        {
            if (Main.dedServ || smoke == null) return;
            smoke.Create(new ParticleInfo(position.ToNumerics(), System.Numerics.Vector2.Zero, Main.rand.NextFloat(MathHelper.TwoPi),
                new Vector2(S(sizeInPixels, SmokeTextureSize)).ToNumerics(), color, duration));
        }
    }
}
