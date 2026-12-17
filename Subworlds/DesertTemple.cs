using Microsoft.Xna.Framework;
using SubworldLibrary;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameContent.Generation;
using Terraria.GameContent.Tile_Entities;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using Point16 = Terraria.DataStructures.Point16;

namespace ReConquest.Subworlds
{
    public class DesertTemple : Subworld
    {
        public override int Width => 800;
        public override int Height => 900;
        public override bool NormalUpdates => false;
        public override bool ShouldSave => false;
        public override bool NoPlayerSaving => false;

        public override List<GenPass> Tasks => new List<GenPass>
        {
            new PassLegacy("Setup", (progress, _) =>
            {
                progress.Message = "Preparing the desert";
                Main.spawnTileX = 217;
                Main.spawnTileY = 207; 
                Main.worldSurface = 225;
                Main.rockLayer = 600;
                progress.Set(1f);
            }, 2f),

            StructurePass("Upper",  "Carving the upper temple", "Structures/AncientCity",  173, 20f),
           

            new PassLegacy("Fix Sensors", (progress, _) =>
            {
                progress.Message = "Calibrating sensors";

                var logicCheckField = typeof(TELogicSensor).GetField("logicCheck");

                for (int i = 0; i < Main.maxTilesX; i++)
                for (int j = 0; j < Main.maxTilesY; j++)
                {
                    Tile t = Main.tile[i, j];
                    if (!t.HasTile || t.TileType != TileID.LogicSensor) continue;

                    var pos = new Point16(i, j);

                    if (TileEntity.ByPosition.TryGetValue(pos, out TileEntity old))
                    {
                        TileEntity.ByID.Remove(old.ID);
                        TileEntity.ByPosition.Remove(pos);
                    }
                    TELogicSensor.Place(i, j);

                    if (TileEntity.ByPosition.TryGetValue(pos, out TileEntity te)
                        && te is TELogicSensor s
                        && s.logicCheck.ToString() == "None")
                    {
                        logicCheckField.SetValue(s,
                            Enum.ToObject(logicCheckField.FieldType, t.TileFrameY / 18 + 1));
                    }
                }

                progress.Set(1f);
            }, 1f),
        };

        private static GenPass StructurePass(string name, string message, string path, int y, float weight)
        {
            return new PassLegacy(name, (progress, _) =>
            {
                progress.Message = message;
                progress.Set(0f);

                Mod mod = ModContent.GetInstance<ReConquest>();
                var pos = new Point16(100, y);

                try
                {
                    if (StructureHelper.API.Generator.IsInBounds(path, mod, pos))
                        StructureHelper.API.Generator.GenerateStructure(path, pos, mod);
                    else
                        mod.Logger.Warn($"[DesertTemple] {name} is out of bounds at {pos.X},{pos.Y}; skipped");
                }
                catch (Exception e)
                {
                    mod.Logger.Error($"[DesertTemple] {name} failed", e);
                }

                progress.Set(1f);
            }, weight);
        }

        public override void DrawMenu(GameTime gameTime)
        {
            base.DrawMenu(gameTime);

            var gen = WorldGenerator.CurrentGenerationProgress;
            if (gen == null)
                return;

            const int width = 400;
            const int height = 16;
            var bar = new Rectangle(Main.screenWidth / 2 - width / 2, Main.screenHeight / 2 + 60, width, height);

            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, bar, Color.White * 0.2f);
            bar.Width = (int)(width * MathHelper.Clamp((float)gen.TotalProgress, 0f, 1f));
            Main.spriteBatch.Draw(TextureAssets.MagicPixel.Value, bar, Color.Orange);
        }
    }
    public class DesertTempleMusic : ModSceneEffect
    {
        public override int Music => MusicLoader.GetMusicSlot(Mod, "Assets/Music/DesertTemple");

        public override SceneEffectPriority Priority => SceneEffectPriority.BossLow;

        public override bool IsSceneEffectActive(Player player)
            => SubworldSystem.IsActive<DesertTemple>();
    }
}
