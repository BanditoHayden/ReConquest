using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ParticleLibrary.Core;
using ParticleLibrary.Core.V3.Particles;
using ReConquest.Assets.GUI.SkillTree;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ReConquest.Assets.Particles
{
    internal class ReticleParticle : Particle
    {
        public static readonly Dictionary<int, ReticleParticle> Active = new();

        private readonly int npcIndex;
        private int age;
        private float spin;
        private float radius;
        public override string Texture => "Terraria/Images/MagicPixel";
        public ReticleParticle(int npcIndex)
        {
            this.npcIndex = npcIndex;
            TimeLeft = 60 * 60;   
        }
        public ReticleParticle() : this(0) { }

        public static void Mark(NPC npc)
        {
            if (Main.dedServ) return;
            if (Active.ContainsKey(npc.whoAmI)) return;

            ParticleSystem.NewParticle(
                npc.Center, Vector2.Zero, new ReticleParticle(npc.whoAmI),
                new Color(255, 70, 60, 0), 1f, Layer.BeforeProjectiles);
        }

        public override void Spawn()
        {
            Active[npcIndex] = this;
            NPC npc = Main.npc[npcIndex];
            radius = MathHelper.Clamp(Math.Max(npc.width, npc.height) * 0.5f + 12f, 28f, 70f);
        }

        public override void Update()
        {
            NPC npc = Main.npc[npcIndex];
            if (!npc.active || npc.GetGlobalNPC<TreeNPC>().huntersMarkTime <= 0)
            {
                Kill();
                return;
            }

            Position = npc.Center;
            age++;
            spin += 0.03f;
        }

        public override void Draw(SpriteBatch spriteBatch, Vector2 location)
        {
            Texture2D px = TextureAssets.MagicPixel.Value;
            Rectangle src = new Rectangle(0, 0, 1, 1);
            Vector2 origin = new Vector2(0.5f);

            float lockIn = MathHelper.Clamp(age / 10f, 0f, 1f);
            float r = radius * (1f + (1f - lockIn) * 1.2f) + (float)Math.Sin(age * 0.12f) * 2f;
            Color c = Color * lockIn;

            for (int i = 0; i < 4; i++)
            {
                float a = spin + i * MathHelper.PiOver2;
                Vector2 p = location + a.ToRotationVector2() * r;
                spriteBatch.Draw(px, p, src, c, a, origin, new Vector2(14f, 3f), SpriteEffects.None, 0f);
            }

            const int segments = 28;
            float ringR = r * 0.85f;
            float arc = ringR * MathHelper.TwoPi / segments;
            for (int k = 0; k < segments; k++)
            {
                float ang = k * MathHelper.TwoPi / segments;
                Vector2 p = location + ang.ToRotationVector2() * ringR;
                spriteBatch.Draw(px, p, src, c * 0.35f, ang + MathHelper.PiOver2, origin,
                    new Vector2(arc, 2f), SpriteEffects.None, 0f);
            }
        }

        public override void Death()
        {
            if (Active.TryGetValue(npcIndex, out var p) && p == this)
                Active.Remove(npcIndex);
        }
    }

    public class ReticleCleanup : ModSystem
    {
        public override void OnWorldUnload() => ReticleParticle.Active.Clear();
    }
}
