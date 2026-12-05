using Microsoft.Xna.Framework;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3;
using ParticleLibrary.Core.V3.Particles;
using ParticleLibrary.Utilities;
using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Assets.Particles
{
    public class MarkPopBehavior : Behavior<ParticleInfo>
    {
        public override string Texture => "Terraria/Images/Extra_98";  

        public override void Update(ref ParticleInfo info)
        {
            info.Velocity *= 0.9f;
            info.Position += info.Velocity;

            float mult = info.Time / (float)info.Duration;
            info.Color = info.InitialColor * mult;
            info.Scale = info.InitialScale * mult;
            info.Time--;
        }

        public class MarkPopSystem : ModSystem
        {
            private const int Duration = 26;
            private static ParticleBuffer<MarkPopBehavior> buffer;

            public override bool IsLoadingEnabled(Mod mod) => !Main.dedServ;

            public override void OnModLoad()
            {
                buffer = new(512);
                ParticleManagerV3.RegisterUpdatable(buffer);
                ParticleManagerV3.RegisterRenderable(Layer.BeforePlayers, buffer);
            }

            public static void Pop(NPC npc)
            {
                if (Main.dedServ || buffer == null) return;

                Vector2 center = npc.Center;
                // float r = Math.Max(npc.width, npc.height) * 0.5f + 10f;
                const float r = 36f;
                float rot = Main.rand.NextFloat(MathHelper.TwoPi);

                Color red = new Color(255, 70, 60, 0);
                Color pale = new Color(255, 200, 180, 0);
                Color shard = new Color(255, 120, 100, 0);

                // main ring
                for (int i = 0; i < 24; i++)
                {
                    Vector2 dir = (i * MathHelper.TwoPi / 24f).ToRotationVector2();
                    Spawn(center + dir * r * 0.6f, dir * r * 0.15f, 0f, new Vector2(14f), red);
                }

                // trailing inner ring
                for (int i = 0; i < 16; i++)
                {
                    Vector2 dir = (i * MathHelper.TwoPi / 16f).ToRotationVector2();
                    Spawn(center + dir * r * 0.3f, dir * r * 0.09f, 0f, new Vector2(9f), pale);
                }

                // four reticle ticks, stretched along their travel direction
                for (int i = 0; i < 4; i++)
                {
                    float a = rot + i * MathHelper.PiOver2;
                    Vector2 dir = a.ToRotationVector2();
                    Spawn(center + dir * r * 0.9f, dir * r * 0.2f, a, new Vector2(30f, 6f), red);
                }

                // shards
                for (int i = 0; i < 6; i++)
                {
                    float a = Main.rand.NextFloat(MathHelper.TwoPi);
                    Vector2 dir = a.ToRotationVector2();
                    Spawn(center + dir * r * 0.5f, dir * r * Main.rand.NextFloat(0.12f, 0.25f), a,
                        new Vector2(18f, 4f), shard);
                }
            }

            private static void Spawn(Vector2 pos, Vector2 vel, float rotation, Vector2 scale, Color color)
            {
                buffer.Create(new ParticleInfo(
                    pos.ToNumerics(), vel.ToNumerics(), rotation, scale.ToNumerics(), color, Duration));
            }
        }


    }
}
