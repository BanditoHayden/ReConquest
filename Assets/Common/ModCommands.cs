using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReConquest.Subworlds;
using SubworldLibrary;
using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;
using static ReConquest.Assets.Common.Helpers;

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
        public class TriggerDebugSystem : ModSystem
        {
            public static bool Show;

            public override void PostDrawTiles()
            {
                if (!Show || Main.dedServ || !SubworldSystem.IsActive<DesertTemple>())
                    return;

                Texture2D pixel = TextureAssets.MagicPixel.Value;
                Player player = Main.LocalPlayer;
                int feetX = (int)(player.Bottom.X / 16f);
                int feetY = (int)(player.Bottom.Y / 16f);

                Main.spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullCounterClockwise, null, Main.GameViewMatrix.TransformationMatrix);

                foreach (TileTriggerPlayer trigger in ModContent.GetContent<TileTriggerPlayer>())
                {
                    Rectangle tiles = trigger.TriggerArea;
                    bool inside = tiles.Contains(feetX, feetY);
                    Color color = inside ? Color.Red : Color.Lime;

                    Vector2 pos = new Vector2(tiles.X * 16, tiles.Y * 16) - Main.screenPosition;
                    Rectangle box = new Rectangle((int)pos.X, (int)pos.Y, tiles.Width * 16, tiles.Height * 16);

                    Main.spriteBatch.Draw(pixel, box, color * 0.25f);
                    Main.spriteBatch.Draw(pixel, new Rectangle(box.X, box.Y, box.Width, 2), color);
                    Main.spriteBatch.Draw(pixel, new Rectangle(box.X, box.Bottom - 2, box.Width, 2), color);
                    Main.spriteBatch.Draw(pixel, new Rectangle(box.X, box.Y, 2, box.Height), color);
                    Main.spriteBatch.Draw(pixel, new Rectangle(box.Right - 2, box.Y, 2, box.Height), color);

                    string label = trigger.GetType().Name + " (" + tiles.X + ", " + tiles.Y + ") " + tiles.Width + "x" + tiles.Height;
                    Utils.DrawBorderString(Main.spriteBatch, label, new Vector2(box.X, box.Y - 22), color, 0.8f);
                }

                foreach (TileBarrier barrier in TileBarrierSystem.All)
                {
                    Rectangle tiles = barrier.Area;
                    bool up = barrier.Raised && !barrier.Open;
                    Color color = up ? Color.Orange : Color.Cyan;

                    Vector2 pos = new Vector2(tiles.X * 16, tiles.Y * 16) - Main.screenPosition;
                    Rectangle box = new Rectangle((int)pos.X, (int)pos.Y, tiles.Width * 16, tiles.Height * 16);

                    Main.spriteBatch.Draw(pixel, box, color * 0.25f);
                    Main.spriteBatch.Draw(pixel, new Rectangle(box.X, box.Y, box.Width, 2), color);
                    Main.spriteBatch.Draw(pixel, new Rectangle(box.X, box.Bottom - 2, box.Width, 2), color);
                    Main.spriteBatch.Draw(pixel, new Rectangle(box.X, box.Y, 2, box.Height), color);
                    Main.spriteBatch.Draw(pixel, new Rectangle(box.Right - 2, box.Y, 2, box.Height), color);

                    string label = barrier.Name + " (" + tiles.X + ", " + tiles.Y + ") " + tiles.Width + "x" + tiles.Height + (up ? " raised" : "");
                    Utils.DrawBorderString(Main.spriteBatch, label, new Vector2(box.X, box.Y - 22), color, 0.8f);
                }

                Main.spriteBatch.End();
            }
        }

        public class TriggersCommand : ModCommand
        {
            public override CommandType Type => CommandType.Chat;
            public override string Command => "triggers";
            public override string Description => "Toggles the trigger hitbox overlay";

            public override void Action(CommandCaller caller, string input, string[] args)
            {
                TriggerDebugSystem.Show = !TriggerDebugSystem.Show;
                caller.Reply(TriggerDebugSystem.Show ? "Trigger hitboxes shown." : "Trigger hitboxes hidden.", Color.Orange);
            }
        }

    }
}
