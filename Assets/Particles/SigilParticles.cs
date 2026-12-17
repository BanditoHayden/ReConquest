using Microsoft.Xna.Framework;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Assets.Particles
{
    public class SigilBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/magic_01";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
        }

        public override void Update(ref ParticleInfo info)
        {
            float life = info.Time / (float)info.Duration;
            float age = 1f - life;

            float fadeIn = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / 0.15f, 0f, 1f));
            float fadeOut = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(life / 0.3f, 0f, 1f));
            float grow = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / 0.25f, 0f, 1f));

            info.Color = info.InitialColor * (fadeIn * fadeOut);
            info.Scale = info.InitialScale * MathHelper.Lerp(0.8f, 1f, grow);
            info.Time--;
        }
    }

    public class SigilBurstBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/magic_01";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
        }

        public override void Update(ref ParticleInfo info)
        {
            float life = info.Time / (float)info.Duration;
            float age = 1f - life;

            info.Color = info.InitialColor * (life * life);
            info.Scale = info.InitialScale * MathHelper.Lerp(1f, 1.3f, age);
            info.Time--;
        }
    }

    public class SigilParticles : ModSystem
    {
        private const bool ScaleIsPixels = true;
        private const float TextureSize = 512f;

        private const float CircumRadius = 153f / 512f;
        private const float CenterOffset = 12f / 512f;

        private static ParticleBuffer<SigilBehavior> sigil;
        private static ParticleBuffer<SigilBurstBehavior> burst;

        public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ;

        public override void OnModLoad()
        {
            sigil = new(32);
            burst = new(32);

            ParticleManagerV3.RegisterUpdatable(sigil);
            ParticleManagerV3.RegisterUpdatable(burst);

            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, sigil);
            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, burst);
        }

        private static float S(float px) => ScaleIsPixels ? px : px / TextureSize;

        public static Vector2 Vertex(Vector2 center, float sizeInPixels, float rotation, int index)
        {
            Vector2 local = new Vector2(0f, CenterOffset) + new Vector2(0f, -CircumRadius).RotatedBy(MathHelper.TwoPi * index / 5f);
            return center + (local * sizeInPixels).RotatedBy(rotation);
        }

        public static void Sigil(Vector2 center, float sizeInPixels, float rotation, Color color, int duration)
        {
            if (Main.dedServ || sigil == null) return;
            sigil.Create(new ParticleInfo(center.ToNumerics(), System.Numerics.Vector2.Zero, rotation,
                new Vector2(S(sizeInPixels)).ToNumerics(), color, duration));
        }

        public static void Burst(Vector2 center, float sizeInPixels, float rotation, Color color, int duration)
        {
            if (Main.dedServ || burst == null) return;
            burst.Create(new ParticleInfo(center.ToNumerics(), System.Numerics.Vector2.Zero, rotation,
                new Vector2(S(sizeInPixels)).ToNumerics(), color, duration));
        }
    }
}
