using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using Terraria.Graphics.Effects;
using Terraria.Graphics.Shaders;
using Terraria.ModLoader;

namespace ReConquest.Assets.Common
{
    // Screen shockwave (ripple distortion) driven by the ripple shader.
    //
    //   ShockwaveSystem.Start(worldPos);                                   // one wave
    //   ShockwaveSystem.Start(worldPos, radius: 450f, frames: 20, strength: 0.4f, shake: 0f);
    //   ShockwaveSystem.StartSequence(worldPos, 3, gapFrames: 30);         // e.g. in a boss's OnSpawn
    //
    // Only one wave is drawn at a time, so keep gapFrames >= frames in a sequence.
    [Autoload(Side = ModSide.Client)]
    public class ShockwaveSystem : ModSystem
    {
        // Set true to use the "Shockwave" filter that vanilla already registers (same shader),
        // if your own .xnb can't be found.
        private const bool UseVanillaFilter = false;

        private const string ShaderPath = "Assets/Shaders/ShockwaveEffect";   // your compiled .xnb, without the extension
        private const string PassName = "Shockwave";
        private const string OwnFilterName = "ReConquest:Shockwave";
        private static string FilterName => UseVanillaFilter ? "Shockwave" : OwnFilterName;

        // ripple look (the same knobs vanilla uses)
        private const float RippleCount = 2f;       // how many rings in the wave
        private const float RippleSize = 5f;        // ring frequency: higher = thinner rings
        private const float ProgressEnd = 3f;       // uProgress runs from 0 to this
        private const float BaseDistortion = 100f;  // pixel-ish strength at strength = 1

        private class Wave
        {
            public Vector2 Center;
            public float Radius;
            public int Frames;
            public float Strength;
            public int Age;
        }

        private class Pending
        {
            public Vector2 Center;
            public float Radius;
            public int Frames;
            public float Strength;
            public float Shake;
            public int Delay;
        }

        private static Wave active;
        private static readonly List<Pending> pending = new();

        public override void Load()
        {
            if (Main.dedServ || UseVanillaFilter)
                return;

            Asset<Effect> fx = Mod.Assets.Request<Effect>(ShaderPath, AssetRequestMode.ImmediateLoad);
            Filters.Scene[OwnFilterName] = new Filter(new ScreenShaderData(fx, PassName), EffectPriority.VeryHigh);
        }

        // radius: how far the ring travels, in world pixels. frames: how long it takes.
        // strength: 1 = vanilla-sized distortion. shake: camera punch (0 = none).
        public static void Start(Vector2 worldCenter, float radius = 1000f, int frames = 30, float strength = 1f, float shake = 8f)
        {
            if (Main.dedServ)
                return;

            active = new Wave
            {
                Center = worldCenter,
                Radius = Math.Max(1f, radius),
                Frames = Math.Max(1, frames),
                Strength = strength,
                Age = 0,
            };

            if (shake > 0f)
            {
                Main.instance.CameraModifiers.Add(new PunchCameraModifier(worldCenter,
                    Main.rand.NextFloat(MathHelper.TwoPi).ToRotationVector2(), shake, 6f, frames, 1000f, "ReConquest/Shockwave"));
            }
        }

        // count waves, one every gapFrames, from the same point.
        public static void StartSequence(Vector2 worldCenter, int count, int gapFrames = 30, float radius = 1000f, int frames = 30, float strength = 1f, float shake = 8f)
        {
            if (Main.dedServ)
                return;

            for (int i = 0; i < count; i++)
            {
                pending.Add(new Pending
                {
                    Center = worldCenter,
                    Radius = radius,
                    Frames = frames,
                    Strength = strength,
                    Shake = shake,
                    Delay = i * gapFrames,
                });
            }
        }

        public override void PostUpdateEverything()
        {
            if (Main.dedServ)
                return;

            TickPending();

            if (active == null)
                return;

            float t = active.Age / (float)active.Frames;
            if (t >= 1f)
            {
                Stop();
                return;
            }

            // work out the ring speed so the front reaches 'Radius' at the end.
            // front radius (in screen heights) = sqrt(progress * speed / (size * PI))
            float radiusInScreens = active.Radius / Math.Max(1f, Main.screenHeight);
            float speed = radiusInScreens * radiusInScreens * RippleSize * MathHelper.Pi / ProgressEnd;

            float progress = t * ProgressEnd;
            float fade = Math.Min(1f, t / 0.08f) * (1f - t * t);   // quick fade-in, smooth fade-out
            float distortion = BaseDistortion * active.Strength * fade;

            Filters.Scene.Activate(FilterName, active.Center).GetShader()
                .UseColor(RippleCount, RippleSize, speed)
                .UseTargetPosition(active.Center)
                .UseProgress(progress)
                .UseOpacity(distortion);

            active.Age++;
        }

        private static void TickPending()
        {
            for (int i = pending.Count - 1; i >= 0; i--)
            {
                Pending p = pending[i];
                if (p.Delay > 0)
                {
                    p.Delay--;
                    continue;
                }

                pending.RemoveAt(i);
                Start(p.Center, p.Radius, p.Frames, p.Strength, p.Shake);
            }
        }

        private static void Stop()
        {
            active = null;
            if (Filters.Scene[FilterName].IsActive())
                Filters.Scene.Deactivate(FilterName);
        }

        public override void OnWorldUnload()
        {
            pending.Clear();
            if (active != null)
                Stop();
        }
    }
}
