using Microsoft.CodeAnalysis;
using Microsoft.Xna.Framework;
using ReConquest.Assets.Particles;
using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;
namespace ReConquest.Items.Accessory
{
    internal class UnnamedAccessory : ModItem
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
            player.GetModPlayer<AccessoryTemp>().HasJavelinAccessory = true;
        }
    }
    public class AccessoryTemp : ModPlayer
    {
        public bool HasJavelinAccessory;
        private const float MinRingSpacing = 140f;   
        private const int RingMemoryTicks = 45;     
        private readonly List<(Vector2 pos, uint expires)> recentRings = new();
        public override void ResetEffects()
        {
            HasJavelinAccessory = false;
        }

        
        public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (hit.DamageType.CountsAsClass(DamageClass.Melee) && HasJavelinAccessory && hit.Crit)
            {
                SpawnJavelin(target, damageDone);
            }
        }
        public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
        {
            if (hit.DamageType.CountsAsClass(DamageClass.Melee) && HasJavelinAccessory && hit.Crit)
            {
                SpawnJavelin(target, damageDone);
            }
        }
        private void SpawnJavelin(NPC target, int damage)
        {
            if (Player.whoAmI != Main.myPlayer)
                return;

            float distance = 300f;

            recentRings.RemoveAll(r => r.expires <= Main.GameUpdateCount);

            Vector2 spawnPos = target.Center;
            bool spacedOut = false;
            float bestDist = -1f;

            for (int attempt = 0; attempt < 12; attempt++)
            {
                float angle = Main.rand.NextFloat(-MathHelper.Pi, 0f);
                Vector2 candidate = target.Center + angle.ToRotationVector2() * distance;

                float nearest = float.MaxValue;
                foreach (var r in recentRings)
                    nearest = Math.Min(nearest, Vector2.Distance(candidate, r.pos));

                if (nearest > bestDist)
                {
                    bestDist = nearest;
                    spawnPos = candidate;
                }
                if (nearest >= MinRingSpacing)
                {
                    spacedOut = true;
                    break;
                }
            }

            Vector2 velocity = (target.Center - spawnPos).SafeNormalize(Vector2.UnitY) * 16f;

            Projectile.NewProjectile(Player.GetSource_OnHit(target), spawnPos, velocity, ProjectileID.JavelinFriendly, damage / 2, Player.whoAmI);

            if (spacedOut)
            {
                for (int i = 0; i < 100; i++)
                {
                    float rotation = velocity.ToRotation();
                    Vector2 outerdustring = Main.rand.NextVector2CircularEdge(0.15f, 0.4f).RotatedBy(rotation);
                    Dust dusty = Dust.NewDustPerfect(spawnPos, DustID.Firework_Yellow, outerdustring * 5, Scale: 0.5f);
                    dusty.noGravity = true;
                }
                recentRings.Add((spawnPos, Main.GameUpdateCount + RingMemoryTicks));
            }
        }


    }
   
}
    

