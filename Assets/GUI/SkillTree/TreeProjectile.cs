using Microsoft.Xna.Framework;
using ReConquest.Projectiles.Summoner;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using ReConquest.Assets.GUI;
using Terraria.WorldBuilding;

namespace ReConquest.Assets.GUI.SkillTree
{
    public class TreeProjectile : GlobalProjectile
    {
        public bool fromSoul;
        public bool hasHit;
        public override bool InstancePerEntity => true;
        public static bool CountsForStreak(Projectile p)
        {
            var t = p.GetGlobalProjectile<TreeProjectile>();
            return p.aiStyle == ProjAIStyleID.Arrow
                && p.DamageType.CountsAsClass(DamageClass.Ranged)
                && !t.fromSoul;
        }
        public override void OnKill(Projectile projectile, int timeLeft)
        {
            if (projectile.owner != Main.myPlayer || hasHit) return;

            var sp = Main.player[projectile.owner].GetModPlayer<TreePlayer>();
            if (sp.HasNode("ranged_outer_4") && CountsForStreak(projectile))
                sp.BreakStreak();   // it never hit anything, so the streak is lost
        }
        public override void OnHitNPC(Projectile projectile, NPC target, NPC.HitInfo hit, int damageDone)
        {
           
            if (projectile.owner != Main.myPlayer) return;

            var sp = Main.player[projectile.owner].GetModPlayer<TreePlayer>();
            if (!hasHit)
            {
                hasHit = true;
                if (sp.HasNode("ranged_outer_4") && CountsForStreak(projectile))
                    sp.AddStreak();
            }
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
