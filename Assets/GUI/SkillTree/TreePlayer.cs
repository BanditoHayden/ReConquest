using Microsoft.Xna.Framework;
using ReConquest.Assets.Particles;
using ReConquest.Projectiles.Ranged;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.Graphics.Effects;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static ReConquest.Assets.Particles.MarkPopBehavior;

namespace ReConquest.Assets.GUI.SkillTree
{
    public class TreePlayer : ModPlayer
    {
        public static bool disableBlur;
        public int unshootingCounter = 0;
        public float gaussianBlurProgress;
        public bool SummonerMines;
        public bool StarlashMines;
        public int unshootingTime = 0;
        public bool IsGrappled;
        public int starlashCooldown;
        public int SkillPoints = 100;
        private bool HoldingSlowRanged => Player.HeldItem.DamageType.CountsAsClass(DamageClass.Ranged) && Player.HeldItem.useTime >= 35;
        private bool superCritThisHit;
        private const int HuntersMarkDuration = 300;     
        private const float HuntersMarkBonus = 0.15f;
        private const float HuntersMarkChance = 0.20f;
        public HashSet<string> UnlockedNodes = new();
        public bool HasNode(string id) => UnlockedNodes.Contains(id);
        private const float SuperCritBonus = 0.5f;
        private static bool CanUseMark(Projectile proj) => proj.DamageType.CountsAsClass(DamageClass.Ranged) && !proj.GetGlobalProjectile<TreeProjectile>().fromSoul;
        private const int StreakMax = 10;
        private const int MarkedHitBonusStacks = 1;
        private bool perfectFormThisHit;
        private const float StreakBonusPerStack = 0.02f;
        private const int PerfectFormStreakCost = 5;
        public int streak;
        public int soulFrenzyTime;
        private const int SoulFrenzyDuration = 180;  
        private const float BountyCritPerStack = 4f;
        private const int BountyMaxStacks = 5;
        private const int BountyDuration = 480;   
        public int bountyStacks;
        public int bountyTime;
        private const int EscapePlanDuration = 180;  
        private const float EscapePlanDamage = 0.7f;
        private const float EscapePlanSpeed = 0.10f;
        private const int EscapePlanCooldown = 180;   
        public int escapePlanCooldownTime;
        private bool wasGrappled;
        public int escapePlanTime;
        public void AddStreak()
        {
            if (streak < StreakMax)
                streak++;
        }

        public void BreakStreak()
        {
            if (HasNode("ranged_mid_3") && IsGrappled)
                return;

            if (streak >= 3)
            {
                int i = CombatText.NewText(Player.getRect(), new Color(160, 160, 160), "Streak lost", dramatic: false, dot: true);
                if (i >= 0 && i < Main.maxCombatText)
                    Main.combatText[i].scale = 0.7f;
            }
            streak = 0;
        }
       
        public override void SaveData(TagCompound tag)
        {
            tag["skillPoints"] = SkillPoints;
            tag["unlockedNodes"] = new List<string>(UnlockedNodes);
        }

        public override void LoadData(TagCompound tag)
        {
            if (tag.ContainsKey("skillPoints"))
                SkillPoints = tag.GetInt("skillPoints");
            UnlockedNodes = new HashSet<string>(tag.GetList<string>("unlockedNodes"));
        }
        public override void ResetEffects()
        {
            StarlashMines = false;
            if(Player.grapCount >= 1)
            {
                IsGrappled = true;
            } else if (Player.grapCount <= 0) { IsGrappled = false; }
            if (soulFrenzyTime > 0) soulFrenzyTime--;
            if (starlashCooldown > 0) starlashCooldown--;
        }
        public override void PostUpdateEquips()
        {
            Item item = new Item();
            if (HasNode("melee_1")) Player.GetDamage(DamageClass.Melee) += 0.05f;
            if (HasNode("melee_2")) Player.GetAttackSpeed(DamageClass.Melee) += 0.08f;
            // ranged
            if (!HasNode("ranged_mid_0")) soulFrenzyTime = 0;
            if (HasNode("ranged_mid_1"))
            {
                if (HasNode("ranged_mid_1") && HoldingSlowRanged)
                    Player.GetDamage(DamageClass.Ranged) += 0.25f;
            }
            if (HasNode("ranged_mid_2"))
            {
                if (Player.HeldItem.DamageType == DamageClass.Ranged)
                {
                    if (Player.GetModPlayer<TreePlayer>().unshootingTime <= 10 && ++Player.GetModPlayer<TreePlayer>().unshootingCounter >= 15)
                    {
                        Player.GetModPlayer<TreePlayer>().unshootingCounter = 0;
                        Player.GetModPlayer<TreePlayer>().unshootingTime++;
                    }

                    if (Player.GetModPlayer<TreePlayer>().unshootingTime > 0)
                    {
                        Player.GetDamage(DamageClass.Ranged) += 0.007f * Player.GetModPlayer<TreePlayer>().unshootingTime;
                        if (Player.controlUseItem)
                        {
                            Player.GetModPlayer<TreePlayer>().unshootingTime = 0;
                        }
                    }
                }
                if (Player.HeldItem.DamageType != DamageClass.Ranged)
                {
                    Player.GetModPlayer<TreePlayer>().unshootingTime = 0;
                }
            }
            if (HasNode("ranged_outer_6"))
            {
                if (wasGrappled && !IsGrappled && !Player.dead
                    && escapePlanTime <= 0 && escapePlanCooldownTime <= 0)
                {
                    escapePlanTime = EscapePlanDuration;
                    if (Player.whoAmI == Main.myPlayer)
                    {
                        int i = CombatText.NewText(Player.getRect(), new Color(140, 210, 255), "Escape Plan", dramatic: false, dot: true);
                        if (i >= 0 && i < Main.maxCombatText)
                            Main.combatText[i].scale = 0.7f;
                    }
                }

                if (escapePlanTime > 0)
                {
                    Player.GetDamage(DamageClass.Ranged) += EscapePlanDamage;
                    Player.moveSpeed += EscapePlanSpeed;
                    escapePlanTime--;

                    // buff just ran out, start the cooldown
                    if (escapePlanTime <= 0)
                        escapePlanCooldownTime = EscapePlanCooldown;
                }
                else if (escapePlanCooldownTime > 0)
                {
                    escapePlanCooldownTime--;
                }
            }
            else
            {
                escapePlanTime = 0;
                escapePlanCooldownTime = 0;
            }
            if (Player.dead)
            {
                escapePlanTime = 0;
                escapePlanCooldownTime = 0;
            }
            wasGrappled = IsGrappled;
            if (HasNode("ranged_outer_5") && IsGrappled)
            {
                Player.endurance += 0.10f;    
                Player.noKnockback = true;
            }
            if (HasNode("ranged_outer_7") && bountyTime > 0)
            {
                Player.GetCritChance(DamageClass.Ranged) += BountyCritPerStack * bountyStacks;
                bountyTime--;
            }
            else
            {
                bountyStacks = 0;
                bountyTime = 0;
            }
            if (!HasNode("ranged_outer_4")) streak = 0;
          
            if (HasNode("ranged_inner_3"))
            {
                if (IsGrappled)
                {
                    Player.GetCritChance(DamageClass.Ranged) += 17f;
                }
            }
            if (HasNode("ranged_inner_1"))
            {
                Player.AddBuff(ModContent.BuffType<SoulStrikeBuff>(), 2);
                int soul = ModContent.ProjectileType<SoulStrike>();
                if (Player.whoAmI == Main.myPlayer && Player.ownedProjectileCounts[soul] < 1)
                {
                    Projectile.NewProjectile(
                        Player.GetSource_FromThis(),
                        Player.Center,
                        Vector2.Zero,
                        soul,
                        SoulStrike.BaseDamage,
                        2f,
                        Player.whoAmI);
                }
            }
            if (HasNode("ranged_inner_2")) 
            if (HasNode("ranged_center"))
            {
               // future balance
            }
           
        }
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            var markData = target.GetGlobalNPC<TreeNPC>();
            bool wasMarked = markData.huntersMarkTime > 0;
            bool perfectHit = perfectFormThisHit;
            perfectFormThisHit = false;

            if (wasMarked)
                MarkPopSystem.Pop(target);
            if (HasNode("ranged_outer_7") && wasMarked && target.life <= 0 && CanUseMark(proj))
            {
                bountyStacks = Math.Min(bountyStacks + 1, BountyMaxStacks);
                bountyTime = BountyDuration;
            }
            if (HasNode("ranged_outer_0") && wasMarked && TreeProjectile.CountsForStreak(proj))
            {

                for (int s = 0; s < MarkedHitBonusStacks; s++)
                    AddStreak();
            }
            if (HasNode("ranged_outer_0") && perfectHit)
            {
                markData.huntersMarkTime = HuntersMarkDuration;  
                ReticleParticle.Mark(target); 
            }
            else if (CanUseMark(proj))
            {
                bool sharpshooter = HasNode("ranged_inner_0") && HoldingSlowRanged;
                bool huntersMark = HasNode("ranged_inner_2");

                if (huntersMark && wasMarked)
                    markData.huntersMarkTime = 0;
                else if (sharpshooter || (huntersMark && Main.rand.NextFloat() < HuntersMarkChance))
                {
                    markData.huntersMarkTime = HuntersMarkDuration;
                    ReticleParticle.Mark(target);
                }
            }
            if (HasNode("ranged_mid_0") && wasMarked && target.life <= 0 && proj.DamageType.CountsAsClass(DamageClass.Ranged))
                soulFrenzyTime = SoulFrenzyDuration;
            if (!superCritThisHit) return;
            superCritThisHit = false;

            if (!hit.Crit || Main.netMode == NetmodeID.Server) return;

            string original = damageDone.ToString();

            Rectangle area = target.Hitbox;
            area.Inflate(150, 150);

            for (int i = 0; i < Main.maxCombatText; i++)
            {
                CombatText ct = Main.combatText[i];

                if (!ct.active || !ct.crit || ct.text != original || !area.Contains(ct.position.ToPoint()))
                    continue;

                var font = FontAssets.CombatText[1].Value;    
                float oldWidth = font.MeasureString(original).X;

                ct.text = original + "!";
                ct.color = Color.Red;

             
                ct.position.X -= (font.MeasureString(ct.text).X - oldWidth) / 2f;
                break;
            }
        }
        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {

            if (HasNode("ranged_inner_3") && IsGrappled && proj.DamageType.CountsAsClass(DamageClass.Ranged))
            {
                modifiers.CritDamage += 0.12f;

            }
            if (HasNode("ranged_inner_2") && CanUseMark(proj) && target.GetGlobalNPC<TreeNPC>().huntersMarkTime > 0)
            {
                modifiers.FinalDamage *= 1f + HuntersMarkBonus;
            }

            if (HasNode("ranged_outer_4") && streak > 0 && TreeProjectile.CountsForStreak(proj)) modifiers.FinalDamage *= 1f + streak * StreakBonusPerStack;
            if (HasNode("ranged_outer_1") && streak >= StreakMax && TreeProjectile.CountsForStreak(proj))
            {
                streak -= PerfectFormStreakCost;
                perfectFormThisHit = true;     
                modifiers.SetCrit();

                if (HasNode("ranged_center"))
                {
                    modifiers.CritDamage += SuperCritBonus;
                    superCritThisHit = true;
                }
            }
            if (HasNode("ranged_center") && proj.DamageType.CountsAsClass(DamageClass.Ranged))
            {
                int overflow = proj.CritChance - 100;
                if (overflow > 0)
                {
                    modifiers.SetCrit();

                    // skip the roll if Perfect Form already made this a Super Crit
                    if (!superCritThisHit && Main.rand.Next(100) < overflow)
                    {
                        modifiers.CritDamage += SuperCritBonus;
                        superCritThisHit = true;
                    }
                }
            }
            
        }
        public override void ModifyWeaponDamage(Item item, ref StatModifier damage)
        {

        }
        public override void ProcessTriggers(TriggersSet triggersSet)
        {

            /* if (TreeUi.testui.JustPressed && Tree.SkillTreeOpen == true)
                 Tree.SkillTreeOpen = false;
             if (TreeUi.testui.JustPressed)
                 ModContent.GetInstance<TreeUi>().ToggleSlideUI();
            */
            if (TreeUi.testui.JustPressed)
            {
                if (Tree.SkillTreeOpen)
                    Tree.SkillTreeOpen = false;
                else
                    ModContent.GetInstance<TreeUi>().ToggleSlideUI();
            }
        }
        public override void PreUpdate()
        {
            if (Player.whoAmI != Main.myPlayer || Main.dedServ) return;
            GaussianBlur();
            if (Tree.SkillTreeOpen == true)
            {
                gaussianBlurProgress += 0.2f;
            }
        }
        private void GaussianBlur()
        {
            if (disableBlur)
            {
                if (Filters.Scene["GaussianBlur"].IsActive() && Main.netMode != NetmodeID.Server)
                {
                    Filters.Scene.Deactivate("GaussianBlur");

                }
                return;
            }
            gaussianBlurProgress -= 0.1f;
            if (Filters.Scene["GaussianBlur"].IsActive() && Main.netMode != NetmodeID.Server)
            {
                Filters.Scene["GaussianBlur"].GetShader().UseColor((float)(gaussianBlurProgress), 1, 1);

            }

            if (gaussianBlurProgress > 0f)
            {
                if (!Filters.Scene["GaussianBlur"].IsActive() && Main.netMode != NetmodeID.Server)
                {
                    Filters.Scene.Activate("GaussianBlur").GetShader().UseColor(1, 1, 1);

                }
            }
            else if (gaussianBlurProgress <= 0f)
            {
                if (Filters.Scene["GaussianBlur"].IsActive() && Main.netMode != NetmodeID.Server)
                {
                    Filters.Scene.Deactivate("GaussianBlur");

                }
            }
            gaussianBlurProgress = MathHelper.Clamp(gaussianBlurProgress, 0f, 1f);
        }
    }
}
