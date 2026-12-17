using Microsoft.Xna.Framework;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Assets.Particles
{
    public class WaveBaseBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/spirowires_11";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
        }

        public override void Update(ref ParticleInfo info)
        {
            float life = info.Time / (float)info.Duration;
            info.Color = info.InitialColor * MathHelper.Clamp(life * 1.5f, 0f, 1f);
            info.Scale = info.InitialScale;
            info.Time--;
        }
    }

    public class WaveBeamParticles : ModSystem
    {
        private const bool ScaleIsPixels = true;
        private const float TextureSize = 512f;

        private static ParticleBuffer<WaveBaseBehavior> wave;

        public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ;

        public override void OnModLoad()
        {
            wave = new(256);

            ParticleManagerV3.RegisterUpdatable(wave);

            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, wave);
        }

        private static float S(float px) => ScaleIsPixels ? px : px / TextureSize;

        public static void Wave(Vector2 center, float sizeInPixels, float rotation, Color color, int duration = 3)
        {
            if (Main.dedServ || wave == null) return;
            wave.Create(new ParticleInfo(center.ToNumerics(), System.Numerics.Vector2.Zero, rotation,
                new Vector2(S(sizeInPixels)).ToNumerics(), color, duration));
        }
    }
}
