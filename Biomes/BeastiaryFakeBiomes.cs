using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Biomes
{
    internal class BeastiaryFakeBiomes
    {
        public class PostEyeBiome : ModBiome
        {
            public override bool IsBiomeActive(Player player) => false;
        }
        public class AnubisBiome : ModBiome
        {
            public override bool IsBiomeActive(Player player) => false;
        }
    }
}
