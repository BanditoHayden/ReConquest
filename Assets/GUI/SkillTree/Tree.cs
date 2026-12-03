using Microsoft.Xna.Framework;
using ReConquest.Assets.Common;
using ReConquest.Projectiles.Summoner;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Assets.GUI.SkillTree
{
    public class Tree
    {
    }
    public class TreePlayer : ModPlayer
    {
        public bool SummonerMines;
        public bool StarlashMines;
        public int starlashCooldown;
        public override void ResetEffects()
        {
            StarlashMines = false;
            if (starlashCooldown > 0) starlashCooldown--;
        }
    }
    public class TreeNPC : GlobalNPC
    {
        public override bool InstancePerEntity => true;

        public int electrifiedTier = 0;
        public int whipTagTime = 0;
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
    public class TreeProjectile : GlobalProjectile
    {
        public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (projectile.owner != Main.myPlayer) return;

            var sp = Main.player[projectile.owner].GetModPlayer<TreePlayer>();

            if (sp.StarlashMines
                && sp.starlashCooldown <= 0
                && (projectile.minion || ProjectileID.Sets.MinionShot[projectile.type])
                && !ProjectileID.Sets.IsAWhip[projectile.type]
                && projectile.type != ModContent.ProjectileType<EchoingStarlashMine>()
                && target.GetGlobalNPC<TreeNPC>().whipTagTime > 0)
            {
                sp.starlashCooldown = 30;   // at most 2 mines per second
                Vector2 vel = Main.rand.NextVector2CircularEdge(1f, 1f) * Main.rand.NextFloat(8f, 16f);
                Projectile.NewProjectile(
                    projectile.GetSource_FromThis(),
                    target.Center,
                    vel,
                    ModContent.ProjectileType<EchoingStarlashMine>(),
                    Math.Max(1, projectile.damage / 2),
                    0f,
                    projectile.owner);
            }
        }
    }

}
