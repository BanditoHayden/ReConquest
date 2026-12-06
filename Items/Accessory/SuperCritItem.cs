using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Items.Accessory
{
    internal class SuperCritItem : ModItem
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
            player.GetModPlayer<SuperCrit>().SuperCritEquipped = true;
        }
    }
    public class SuperCrit : ModPlayer
    {
        private bool superCritThisHit;
        private const float SuperCritBonus = 0.5f;

        public bool SuperCritEquipped;
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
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
            if (SuperCritEquipped)
            {
                modifiers.CritDamage += SuperCritBonus;
                superCritThisHit = true;
                if (proj.DamageType.CountsAsClass(DamageClass.Ranged))
                {
                    int overflow = proj.CritChance - 100;
                    if (overflow > 0)
                    {
                        modifiers.SetCrit();

                        if (!superCritThisHit && Main.rand.Next(100) < overflow)
                        {
                            modifiers.CritDamage += SuperCritBonus;
                            superCritThisHit = true;
                        }
                    }
                }
            }
        }
    }
    
}
