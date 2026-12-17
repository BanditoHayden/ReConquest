using System;
using Microsoft.Xna.Framework;
using ReConquest.Assets.Common;
using ReConquest.Assets.Particles;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.NPCs.Bosses.Anubis
{

    public class SigilAttack
    {
        public const int Duration = 135;

        private const float DamageFraction = 0.22f;
        private const float SigilSize = 1000f;
        private const float BeamSpeed = 14f;
        private const int Telegraph = 44;
        private const int FirstFire = 45;
        private const int SecondStart = 60;

        private static readonly Color SigilColor = new Color(170, 100, 255, 0);
        private static readonly Color BurstColor = new Color(255, 215, 130, 0);
        private static readonly Color TelegraphColor = new Color(190, 110, 255, 0);
        private static readonly Color Blue = new Color(110, 160, 255);

        private readonly Vector2[] centers = new Vector2[2];
        private readonly float[] rotations = new float[2];

        public bool Update(NPC npc, Player target, int timer, int seed, bool phase2)
        {
            float baseRotation = (seed % 1000) / 1000f * MathHelper.TwoPi / 5f;

            Step(npc, target, timer, 1, 0, baseRotation, 80);

            if (phase2)
                Step(npc, target, timer, SecondStart, 1, baseRotation + MathHelper.Pi / 5f, 75);

            return timer >= (phase2 ? Duration : 95);
        }

        private void Step(NPC npc, Player target, int timer, int start, int slot, float rotation, int sigilLife)
        {
            int fire = start + Telegraph;

            if (timer == start)
            {
                centers[slot] = target.Center;
                rotations[slot] = rotation;

                if (!Main.dedServ)
                {
                    SigilParticles.Sigil(centers[slot], SigilSize, rotation, SigilColor, sigilLife);

                    for (int i = 0; i < 5; i++)
                    {
                        Vector2 a = SigilParticles.Vertex(centers[slot], SigilSize, rotation, i);
                        Vector2 b = SigilParticles.Vertex(centers[slot], SigilSize, rotation, (i + 2) % 5);
                        TelegraphLine line = TelegraphSystem.Create(a, b, Telegraph, TelegraphColor, 3f);
                        line.Dashed = true;
                    }
                }
            }

            if (timer == fire)
            {
                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item124, centers[slot]);
                    SigilParticles.Burst(centers[slot], SigilSize, rotations[slot], BurstColor, 16);
                }

                for (int i = 0; i < 5; i++)
                {
                    Vector2 a = SigilParticles.Vertex(centers[slot], SigilSize, rotations[slot], i);
                    Vector2 b = SigilParticles.Vertex(centers[slot], SigilSize, rotations[slot], (i + 2) % 5);

                    if (!Main.dedServ)
                        BeholderRayParticles.Flare(a, Blue, 140f, 12);

                    if (Main.netMode != NetmodeID.MultiplayerClient)
                    {
                        Vector2 velocity = (b - a).SafeNormalize(Vector2.UnitX) * BeamSpeed;
                        Projectile.NewProjectile(npc.GetSource_FromAI(), a, velocity, ModContent.ProjectileType<SigilBolt>(), (int)(npc.damage * DamageFraction), 1f, Main.myPlayer);
                    }
                }
            }
        }
    }
}
