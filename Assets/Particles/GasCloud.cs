using Microsoft.Xna.Framework;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Assets.Particles
{
    public class PoisonSmokeBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/smoke_05";
        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
            info.Scale = info.InitialScale * 0.9f;
        }
        public override void Update(ref ParticleInfo info)
        {
            info.Velocity *= 0.99f;
            info.Position += info.Velocity;

            float life = info.Time / (float)info.Duration;      
            float age = 1f - life;

            float fadeIn = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / 0.35f, 0f, 1f));
            float fadeOut = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(life / 0.5f, 0f, 1f));

            info.Color = info.InitialColor * (fadeIn * fadeOut);
            info.Scale = info.InitialScale * (0.9f + 0.25f * age);  
            info.Time--;
        }
    }

    public class PoisonGasSystem : ModSystem
    {
        
        private const bool ScaleIsPixels = true;
        private const float TextureSize = 128f;   

        private static ParticleBuffer<PoisonSmokeBehavior> buffer;

        public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ;

        public override void OnModLoad()
        {
            buffer = new(512);
            ParticleManagerV3.RegisterUpdatable(buffer);
            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, buffer);
        }

        public static void Puff(Vector2 pos, Vector2 vel, float sizeInPixels, int duration)
        {
            if (Main.dedServ || buffer == null) return;

            float size = ScaleIsPixels ? sizeInPixels : sizeInPixels / TextureSize;

            byte g = (byte)Main.rand.Next(120, 165);
            Color color = new Color(60, g, 40, 0);
            float rot = Main.rand.NextFloat(MathHelper.TwoPi);

            buffer.Create(new ParticleInfo(pos.ToNumerics(), vel.ToNumerics(), rot, new Vector2(size).ToNumerics(), color, duration));
        }
    }
}
