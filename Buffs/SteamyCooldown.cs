using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Buffs
{
    public class SteamyCooldown : ModBuff
    {
        public override string Texture => "ReConquest/Buffs/Steamy";

        public override void SetStaticDefaults()
        {
            Main.debuff[Type] = true;        
            Main.buffNoSave[Type] = false;
        }
    }
}