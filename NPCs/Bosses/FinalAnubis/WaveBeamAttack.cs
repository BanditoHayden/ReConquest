using System;
using Microsoft.Xna.Framework;
using ReConquest.Assets.Particles;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.NPCs.Bosses.Anubis
{
    public class WaveBeamAttack
    {
        public const int Duration = 180;

        private const float DamageFraction = 0.35f;
        private const float BaseLift = 200f;
        private const float Predict = 14f;

        private static readonly Color Flash = new Color(110, 160, 255);

        public bool Update(NPC npc, Player target, int timer, int seed, bool phase2)
        {
            if (timer == 1)
            {
                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item8, npc.Center);
                    BeholderRayParticles.Flare(npc.Center, Flash, 240f, 12);
                }

                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 destination = new Vector2(target.Center.X + target.velocity.X * Predict, target.Center.Y - BaseLift);
                    Vector2 velocity = (destination - npc.Center) / WaveBeamBase.Flight;
                    Projectile.NewProjectile(npc.GetSource_FromAI(), npc.Center, velocity, ModContent.ProjectileType<WaveBeamBase>(), (int)(npc.damage * DamageFraction), 0f, Main.myPlayer, WaveBeamBase.Flight);
                }
            }

            return timer >= Duration;
        }
    }
}
