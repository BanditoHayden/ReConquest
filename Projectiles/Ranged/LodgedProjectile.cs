using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Projectiles.Ranged
{
    public class LodgedProjectile : ModProjectile
    {
            public const int MaxStacks = 5;
            private const int LodgedTime = 300;   
            private const int BurstTime = 8;      
            private const int BurstSize = 64;    
            private const int FadeTime = 30;     

            private int TargetIndex => (int)Projectile.ai[0];
            private bool Bursting => Projectile.ai[1] == 1f;

            private Vector2 offset;      
            private bool initialized;
            private bool burstStarted;


            public override void SetDefaults()
            {
                Projectile.width = 12;
                Projectile.height = 12;
                Projectile.friendly = false;        
                Projectile.hostile = false;
                Projectile.DamageType = DamageClass.Ranged;
                Projectile.tileCollide = false;
                Projectile.ignoreWater = true;
                Projectile.penetrate = -1;
                Projectile.timeLeft = LodgedTime;

                Projectile.usesLocalNPCImmunity = true;
                Projectile.localNPCHitCooldown = -1;
            }

            public override bool? CanHitNPC(NPC target)
                => Bursting && target.whoAmI == TargetIndex ? (bool?)null : false;

            public override void AI()
            {
                if (TargetIndex < 0 || TargetIndex >= Main.maxNPCs || !Main.npc[TargetIndex].active)
                {
                    Projectile.Kill();
                    return;
                }

                NPC target = Main.npc[TargetIndex];

                if (!initialized)
                {
                    initialized = true;

                    offset = Projectile.Center - target.Center;

                    Projectile.rotation = Projectile.velocity.ToRotation() + MathHelper.PiOver2;
                    Projectile.velocity = Vector2.Zero;

                    if (Projectile.owner == Main.myPlayer && CountPins() >= MaxStacks)
                        BurstAll();
                }

                Projectile.Center = target.Center + offset;

                if (Bursting && !burstStarted)
                {
                    burstStarted = true;
                    Projectile.friendly = true;
                    Projectile.Resize(BurstSize, BurstSize);
                    Projectile.timeLeft = BurstTime;
                    Projectile.Opacity = 1f;

                    SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.25f, Pitch = 0.4f }, Projectile.Center);

                    for (int i = 0; i < 8; i++)
                    {
                        Dust d = Dust.NewDustDirect(Projectile.position, Projectile.width, Projectile.height,
                            DustID.RedTorch, 0f, 0f, 100, default, 1.3f);
                        d.noGravity = true;
                        d.velocity *= 2f;
                    }
                }

                if (!Bursting && Projectile.timeLeft < FadeTime)
                    Projectile.Opacity = Projectile.timeLeft / (float)FadeTime;
            }
            private int CountPins()
            {
                int count = 0;
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p.active && p.type == Projectile.type && p.owner == Projectile.owner
                        && (int)p.ai[0] == TargetIndex && p.ai[1] != 1f)
                        count++;
                }
                return count;
            }

            private void BurstAll()
            {
                for (int i = 0; i < Main.maxProjectiles; i++)
                {
                    Projectile p = Main.projectile[i];
                    if (p.active && p.type == Projectile.type && p.owner == Projectile.owner
                        && (int)p.ai[0] == TargetIndex && p.ai[1] != 1f)
                    {
                        p.ai[1] = 1f;
                        p.netUpdate = true;
                    }
                }
            }
        }
    }

// spawn the projectile
/*Projectile.NewProjectile(
    proj.GetSource_FromThis(),
    proj.Center,                                  // where the arrow struck
    proj.velocity.SafeNormalize(Vector2.UnitX),   // only used for the arrow's angle
    ModContent.ProjectileType<Pincushion>(),
    Math.Max(1, damageDone / 2),                  // burst damage per pin
    0f,
    Player.whoAmI,
    ai0: target.whoAmI);        
 * 
 */