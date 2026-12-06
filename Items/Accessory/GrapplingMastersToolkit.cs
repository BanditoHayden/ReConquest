using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Items.Accessory
{
    public class GrapplingMastersToolkit : ModItem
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
            player.GetModPlayer<MasterKit>().MasterKitEquipped = true;
        }
    }
    public class MasterKit : ModPlayer
    {
        public bool MasterKitEquipped;
        public bool IsGrappled;
        public override void ResetEffects()
        {
            if (Player.grapCount >= 1)
            {
                IsGrappled = true;
            }
            else if (Player.grapCount <= 0) { IsGrappled = false; }
        }
        public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
        {
            if (IsGrappled && proj.DamageType.CountsAsClass(DamageClass.Ranged))
            {
                modifiers.CritDamage += 0.12f;
            }
        }
        public override void PostUpdateEquips()
        {
            if (IsGrappled)
            {
                Player.endurance += 0.10f;
                Player.noKnockback = true;
                Player.GetCritChance(DamageClass.Ranged) += 17f;
            }
        }
    }
}
