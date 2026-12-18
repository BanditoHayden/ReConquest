using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using ReConquest.Items.Accessory;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Assets.Particles
{
    public class ReticleBarBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "Terraria/Images/MagicPixel";

        public override void Initialize(ref ParticleInfo info)
        {
            info.Color = Color.Transparent;
        }

        public override void Update(ref ParticleInfo info)
        {
            float age = 1f - info.Time / (float)info.Duration;
            float k = 1f - Math.Abs(2f * age - 1f);

            info.Color = info.InitialColor * k;
            info.Scale = info.InitialScale;
            info.Time--;
        }
    }

    public class ReticleParticle : ModSystem
    {
        private const int Segments = 28;

        private static readonly Color ReticleColor = new Color(255, 70, 60, 0);
        private static readonly Dictionary<int, int> marks = new Dictionary<int, int>();
        private static readonly List<int> keys = new List<int>();

        private static ParticleBuffer<ReticleBarBehavior> bars;

        public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ;

        public override void OnModLoad()
        {
            bars = new(1024);

            ParticleManagerV3.RegisterUpdatable(bars);
            ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, bars);
        }

        public override void OnWorldUnload()
        {
            marks.Clear();
        }

        public static void Mark(NPC npc)
        {
            if (Main.dedServ)
                return;

            marks.TryAdd(npc.whoAmI, 0);
        }

        public override void PostUpdateEverything()
        {
            if (bars == null || marks.Count == 0)
                return;

            keys.Clear();
            keys.AddRange(marks.Keys);

            foreach (int key in keys)
            {
                NPC npc = Main.npc[key];

                if (!npc.active || npc.GetGlobalNPC<MarkNPC>().huntersMarkTime <= 0)
                {
                    marks.Remove(key);
                    continue;
                }

                int age = marks[key] + 1;
                marks[key] = age;

                Emit(npc, age);
            }
        }

        private static void Emit(NPC npc, int age)
        {
            float radius = MathHelper.Clamp(Math.Max(npc.width, npc.height) * 0.5f + 12f, 28f, 70f);
            float spin = age * 0.03f;
            float lockIn = MathHelper.Clamp(age / 10f, 0f, 1f);
            float r = radius * (1f + (1f - lockIn) * 1.2f) + MathF.Sin(age * 0.12f) * 2f;
            Color color = ReticleColor * lockIn;
            Vector2 center = npc.Center;

            for (int i = 0; i < 4; i++)
            {
                float a = spin + i * MathHelper.PiOver2;
                Bar(center + a.ToRotationVector2() * r, a, new Vector2(14f, 3f), color);
            }

            float ringRadius = r * 0.85f;
            float arc = ringRadius * MathHelper.TwoPi / Segments;

            for (int k = 0; k < Segments; k++)
            {
                float angle = k * MathHelper.TwoPi / Segments;
                Bar(center + angle.ToRotationVector2() * ringRadius, angle + MathHelper.PiOver2, new Vector2(arc, 2f), color * 0.35f);
            }
        }

        private static void Bar(Vector2 position, float rotation, Vector2 size, Color color)
        {
            bars.Create(new ParticleInfo(position.ToNumerics(), System.Numerics.Vector2.Zero, rotation, size.ToNumerics(), color, 2));
        }
    }
}
