using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.ModLoader;

namespace ReConquest.Assets.Common
{
    internal class ModCommands : ModSystem
    {
        public class TilePosCommand : ModCommand
        {
            public override CommandType Type => CommandType.Chat;
            public override string Command => "tilepos";
            public override string Description => "Shows the tile under the mouse and the tile you stand on";

            public override void Action(CommandCaller caller, string input, string[] args)
            {
                Point mouse = Main.MouseWorld.ToTileCoordinates();
                Point self = caller.Player.Center.ToTileCoordinates();

                caller.Reply($"Mouse tile: {mouse.X}, {mouse.Y}");
                caller.Reply($"Your tile: {self.X}, {self.Y}");
            }
        }
        
    }
}
