using Microsoft.Xna.Framework;
using ReConquest.Buffs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Assets.Common
{
    public class MyPlayer : ModPlayer
    {
        public bool windGrass;
        public int OutbreakShake = 0;

        public int emeraldCD = 0;
        public bool emerald = false;
        public bool emeraldBoom = false;
        public float ScreenShake;
        public int BeamActive = 0;


        public override void ResetEffects()
        {
            windGrass = false;
            if (Player.GetModPlayer<MyPlayer>().emeraldCD > 0)
            {
                emeraldCD--;
                Player.GetModPlayer<MyPlayer>().emerald = false;
                if (Player.GetModPlayer<MyPlayer>().emeraldCD == 1)
                {
                    Player.GetModPlayer<MyPlayer>().emeraldBoom = false;
                    Terraria.Dust.NewDust(Player.position, 32, 48, DustID.GreenFairy);
                    Terraria.Dust.NewDust(Player.position, 32, 48, DustID.GreenFairy);
                    Terraria.Dust.NewDust(Player.position, 32, 48, DustID.GreenFairy);
                    Terraria.Dust.NewDust(Player.position, 32, 48, DustID.GreenFairy);
                    Terraria.Dust.NewDust(Player.position, 32, 48, DustID.GreenFairy);
                    Terraria.Dust.NewDust(Player.position, 32, 48, DustID.GreenFairy);
                    Terraria.Dust.NewDust(Player.position, 32, 48, DustID.GreenFairy);
                    Terraria.Dust.NewDust(Player.position, 32, 48, DustID.GreenFairy);
                }
            }
        }
        public override void PostUpdateRunSpeeds()
        {
            if (windGrass == true)
            {
                Player.noFallDmg = true;
                Player.accRunSpeed += Main.windSpeedCurrent * 10;
            }
        }
        public override void ModifyScreenPosition()
        {
            if (ScreenShake > 0.1f)
            {
                Main.screenPosition += new Vector2(Main.rand.NextFloat(ScreenShake), Main.rand.NextFloat(ScreenShake));

                ScreenShake *= 0.9f;
            }

            if (OutbreakShake > 0)
            {
                Main.screenPosition += new Vector2(Main.rand.Next(-1, 2), Main.rand.Next(-1, 2));
                OutbreakShake--;
            }
        }
        public override void PostUpdate()
        {
            if (OutbreakShake > 0)
            {
                OutbreakShake--;
            }
            if (Player.HasBuff(ModContent.BuffType<Overheat>()))
            {
                BeamActive = 0;
            }
        }
        public override void OnEnterWorld()
        {
            Main.NewText("test");
        }
    }
   
}
