using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;

namespace ReConquest.Assets.GUI.SkillTree
{
    public class TreeNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        public int electrifiedTier = 0;
        public int whipTagTime = 0;
        public int huntersMarkTime = 0;
        public override void ResetEffects(NPC npc)
        {
            electrifiedTier = 0;
        }
        public override void OnHitByProjectile(NPC npc, Projectile projectile, NPC.HitInfo hit, int damageDone)
        {
            if (ProjectileID.Sets.IsAWhip[projectile.type])
                whipTagTime = 240;
        }
        public override void PostAI(NPC npc)
        {
            if (huntersMarkTime > 0) huntersMarkTime--;
            if (whipTagTime > 0) whipTagTime--;
        }
        public override void UpdateLifeRegen(NPC npc, ref int damage)
        {
            if (electrifiedTier > 0)
            {
                if (npc.lifeRegen > 0)
                {
                    npc.lifeRegen = 0;
                }
                npc.lifeRegen -= 70 * electrifiedTier;
                if (damage < 10 * electrifiedTier)
                {
                    damage = 10 * electrifiedTier;
                }
            }
        }
      
        public override void DrawEffects(NPC npc, ref Color drawColor)
        {
            if (huntersMarkTime > 0 && Main.rand.NextBool(6))
            {
                Dust d = Dust.NewDustPerfect(npc.Top + new Vector2(Main.rand.NextFloat(-8f, 8f), -10f),
                    DustID.RedTorch, Vector2.Zero, 100, default, 1.2f);
                d.noGravity = true;
            }
            if (electrifiedTier > 0)
            {
                for (int i = 0; i < electrifiedTier; i++)
                {
                    int dust = Dust.NewDust(npc.position, npc.width, npc.height, 226, npc.velocity.X * 0f, npc.velocity.Y * 0f, 100, default(Color), .4f);
                    Main.dust[dust].noGravity = true;
                }
            }
        }
    }
}
