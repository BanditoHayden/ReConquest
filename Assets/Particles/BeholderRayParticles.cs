using System;
using Microsoft.Xna.Framework;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using Terraria;
using Terraria.ModLoader;

// Textures (128x128, black background = additive only), all in ReConquest/Assets/Textures/:
//   trace_01.png  -> normal ray bolt
//   trace_04.png  -> Disintegrate ray (jagged)
//   flare_01.png  -> muzzle flash + impact

namespace ReConquest.Assets.Particles
{
    internal static class RayFade
    {
        // smooth in/out so short-lived particles blend into a streak instead of popping
        public static void Apply(ref ParticleInfo info, float inFrac, float outFrac)
        {
            float life = info.Time / (float)info.Duration;   // 1 -> 0
            float age = 1f - life;
            float fadeIn = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(age / inFrac, 0f, 1f));
            float fadeOut = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(life / outFrac, 0f, 1f));
            info.Color = info.InitialColor * (fadeIn * fadeOut);
        }
    }

    public class RayBoltBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/trace_01";

        public override void Initialize(ref ParticleInfo info) { info.Color = Color.Transparent; }

        public override void Update(ref ParticleInfo info)
        {
            RayFade.Apply(ref info, 0.3f, 0.5f);
            info.Time--;
        }
    }

    public class RayLightningBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/trace_04";

        public override void Initialize(ref ParticleInfo info) { info.Color = Color.Transparent; }

        public override void Update(ref ParticleInfo info)
        {
            RayFade.Apply(ref info, 0.3f, 0.5f);
            info.Time--;
        }
    }

    public class RayFlareBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "ReConquest/Assets/Textures/flare_01";

        public override void Initialize(ref ParticleInfo info) { info.Color = Color.Transparent; }

        public override void Update(ref ParticleInfo info)
        {
            float age = 1f - info.Time / (float)info.Duration;
            RayFade.Apply(ref info, 0.15f, 0.7f);
            info.Scale = info.InitialScale * MathHelper.Lerp(0.5f, 1.1f, age);   // pops outward
            info.Time--;
        }
    }

    public class BeholderRayParticles : ModSystem
    {
        // Same switch as the other particle systems: set false if sizes come out wrong.
        private const bool ScaleIsPixels = true;
        private const float TextureSize = 128f;

        // size of the whole texture square (the visible streak is a fraction of this)
        private const float BoltWidth = 110f, BoltLength = 150f;
        private const float LightningWidth = 160f, LightningLength = 200f;

        // how far ahead of the texture center the bright head sits, as a fraction of its length
        private const float BoltHeadOffset = 0.17f;

        private static ParticleBuffer<RayBoltBehavior> bolts;
        private static ParticleBuffer<RayLightningBehavior> lightning;
        private static ParticleBuffer<RayFlareBehavior> flares;

        public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ;

        public override void OnModLoad()
        {
            bolts = new(512);
            lightning = new(256);
            flares = new(128);

            ParticleManagerV3.RegisterUpdatable(bolts);
            ParticleManagerV3.RegisterUpdatable(lightning);
            ParticleManagerV3.RegisterUpdatable(flares);

            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, bolts);
            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, lightning);
            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, flares);
        }

        private static float S(float px) => ScaleIsPixels ? px : px / TextureSize;

        // alpha 0 = additive. Dim on purpose: 3 overlapping copies stack into the final brightness.
        private static Color Additive(Color c, float k) => new Color((int)(c.R * k), (int)(c.G * k), (int)(c.B * k), 0);

        // Call once per tick from the projectile. 'dir' is the normalized velocity.
        public static void Bolt(Vector2 center, Vector2 dir, bool jagged, Color color)
        {
            if (Main.dedServ || bolts == null) return;

            // textures point "up"; rotate so the head leads
            float rot = dir.ToRotation() + MathHelper.PiOver2;

            if (jagged)
            {
                lightning.Create(new ParticleInfo(center.ToNumerics(), System.Numerics.Vector2.Zero, rot,
                    new Vector2(S(LightningWidth), S(LightningLength)).ToNumerics(), Additive(color, 0.6f), 3));
            }
            else
            {
                // pull the texture back so its bright head sits on the projectile
                Vector2 pos = center - dir * (BoltHeadOffset * BoltLength);
                bolts.Create(new ParticleInfo(pos.ToNumerics(), System.Numerics.Vector2.Zero, rot,
                    new Vector2(S(BoltWidth), S(BoltLength)).ToNumerics(), Additive(color, 0.55f), 3));
            }
        }

        // Muzzle flash / impact.
        public static void Flare(Vector2 pos, Color color, float sizeInPixels, int duration)
        {
            if (Main.dedServ || flares == null) return;
            flares.Create(new ParticleInfo(pos.ToNumerics(), System.Numerics.Vector2.Zero, 0f,
                new Vector2(S(sizeInPixels)).ToNumerics(), Additive(color, 0.8f), duration));
        }
    }
}
