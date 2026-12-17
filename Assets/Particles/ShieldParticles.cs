using Microsoft.Xna.Framework;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using Terraria;
using Terraria.ModLoader;


namespace ReConquest.Assets.Particles
{
    public class ShieldGlowBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/circle_02";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;  
        }

        public override void Update(ref ParticleInfo info)
        {
            float life = info.Time / (float)info.Duration;   
            float age = 1f - life;

            float fadeIn = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / 0.4f, 0f, 1f));
            float fadeOut = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(life / 0.6f, 0f, 1f));

            info.Color = info.InitialColor * (fadeIn * fadeOut);
            info.Scale = info.InitialScale;
            info.Time--;
        }
    }

    public class ShieldPulseBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/circle_02";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
        }

        public override void Update(ref ParticleInfo info)
        {
            float life = info.Time / (float)info.Duration;
            float age = 1f - life;

            float fadeIn = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / 0.25f, 0f, 1f));
            float fadeOut = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(life / 0.5f, 0f, 1f));

            info.Color = info.InitialColor * (fadeIn * fadeOut);
            info.Scale = info.InitialScale * MathHelper.Lerp(1f, 0.45f, age);   
            info.Time--;
        }
    }

    public class ShieldParticles : ModSystem
    {
        private const bool ScaleIsPixels = true;
        private const float TextureSize = 128f;

        private static ParticleBuffer<ShieldGlowBehavior> glow;
        private static ParticleBuffer<ShieldPulseBehavior> pulse;

        public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ;

        public override void OnModLoad()
        {
            glow = new(256);
            pulse = new(64);

            ParticleManagerV3.RegisterUpdatable(glow);
            ParticleManagerV3.RegisterUpdatable(pulse);

            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, glow);
            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, pulse);
        }

        private static float S(float px) => ScaleIsPixels ? px : px / TextureSize;

        public static void Glow(Vector2 center, float sizeInPixels, Color color)
        {
            if (Main.dedServ || glow == null) return;
            glow.Create(new ParticleInfo(center.ToNumerics(), System.Numerics.Vector2.Zero, 0f,
                new Vector2(S(sizeInPixels)).ToNumerics(), color, 6));
        }

        public static void Pulse(Vector2 center, float startSizeInPixels, Color color, int duration)
        {
            if (Main.dedServ || pulse == null) return;
            pulse.Create(new ParticleInfo(center.ToNumerics(), System.Numerics.Vector2.Zero, 0f,
                new Vector2(S(startSizeInPixels)).ToNumerics(), color, duration));
        }
    }
}
