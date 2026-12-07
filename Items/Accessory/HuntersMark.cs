using ReConquest.Assets.Particles;
using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static ReConquest.Assets.Particles.MarkPopBehavior;

namespace ReConquest.Items.Accessory
{
    public class HuntersMark : ModItem
    {
        public override void SetDefaults()
        {
            Item.width = 28;
            Item.height = 28;
            Item.accessory = true;
            Item.rare = ItemRarityID.Orange;
            Item.value = Item.sellPrice(gold: 2);
        }
        public override void UpdateAccessory(Player player, bool hideVisual)
        {
            player.GetModPlayer<HunterPlayer>().HuntersMarkEquipped = true;
        }
    }
    public class HunterPlayer : ModPlayer
    {
        public bool HuntersMarkEquipped;
        private const int HuntersMarkDuration = 300;
        private const float HuntersMarkBonus = 0.30f;
        private const float HuntersMarkChancePerUseTime = 0.01f;
        private const float HuntersMarkMinChance = 0.05f;
        private const float HuntersMarkMaxChance = 0.60f;
        private const int HuntersMarkCooldown = 120;
        public int huntersMarkCooldownTime;
        private const float BountyCritPerStack = 4f;
        private const int BountyMaxStacks = 5;
        private const int BountyDuration = 480;     
        public int bountyStacks;
        public int bountyTime;
        private static bool CanUseMark(Projectile proj) => proj.DamageType.CountsAsClass(DamageClass.Ranged);
        private float GetMarkChance() => Math.Clamp(Player.HeldItem.useTime * HuntersMarkChancePerUseTime, HuntersMarkMinChance, HuntersMarkMaxChance);
        public override void ResetEffects()
        {
            HuntersMarkEquipped = false;
            if (huntersMarkCooldownTime > 0) huntersMarkCooldownTime--;
        }
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            var markData = target.GetGlobalNPC<MarkNPC>();
            bool wasMarked = markData.huntersMarkTime > 0;
            if (wasMarked)
                MarkPopSystem.Pop(target);
            if (HuntersMarkEquipped && wasMarked && target.life <= 0 && CanUseMark(proj))
            {
                bountyStacks = Math.Min(bountyStacks + 1, BountyMaxStacks);
                bountyTime = BountyDuration;
            }
            if (CanUseMark(proj))
            {
                
                if (HuntersMarkEquipped && wasMarked)
                    markData.huntersMarkTime = 0;
                else if (HuntersMarkEquipped && huntersMarkCooldownTime <= 0 && Main.rand.NextFloat() < GetMarkChance())
                {
                    markData.huntersMarkTime = HuntersMarkDuration;
                    huntersMarkCooldownTime = HuntersMarkCooldown;
                    ReticleParticle.Mark(target);
                }
            }
        }
        public override void PostUpdateEquips()
        {
            if (HuntersMarkEquipped && bountyTime > 0)
            {
                Player.GetCritChance(DamageClass.Ranged) += BountyCritPerStack * bountyStacks;
                bountyTime--;
            }
            else
            {
                bountyStacks = 0;
                bountyTime = 0;
            }
        }
        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (HuntersMarkEquipped && CanUseMark(proj) && target.GetGlobalNPC<MarkNPC>().huntersMarkTime > 0)
            {
                modifiers.FinalDamage *= 1f + HuntersMarkBonus;
            }
        }

    }
    public class MarkNPC : GlobalNPC 
    {
        public int huntersMarkTime = 0;
        public override bool InstancePerEntity => true;
        public override void PostAI(NPC npc)
        {
            if (huntersMarkTime > 0) huntersMarkTime--;
        }
    }
}
