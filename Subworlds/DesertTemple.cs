using Microsoft.Xna.Framework;
using SubworldLibrary;
using System;
using System.Collections.Generic;
using System.Linq;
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
                Main.spawnTileX = 280;
                Main.spawnTileY = 163; // verify this is open air
                Main.worldSurface = 225;
                Main.rockLayer = 243;
                progress.Set(1f);
            }, 2f),

            StructurePass("Upper",  "Carving the upper temple", "Structures/DesertTempleUpper",  173, 20f),
            StructurePass("Middle", "Building the inner halls", "Structures/DesertTempleMiddle", 243, 35f),
            StructurePass("Lower",  "Digging the lower vaults", "Structures/DesertTempleLower",  397, 43f),

            new PassLegacy("Fix Sensors", (progress, _) =>
            {
                progress.Message = "Calibrating sensors";
                int ok = 0, noEntity = 0, setManually = 0;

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

                    if (TileEntity.ByPosition.TryGetValue(pos, out TileEntity te) && te is TELogicSensor s)
                    {
                        if (s.logicCheck.ToString() == "None")
                        {
                            logicCheckField.SetValue(s,
                                Enum.ToObject(logicCheckField.FieldType, t.TileFrameY / 18 + 1));
                            setManually++;
                        }
                        ok++;
                    }
                    else
                    {
                        noEntity++;
                    }
                }

                ModContent.GetInstance<ReConquest>().Logger.Info(
                    $"[DesertTemple] sensors: ok={ok}, noEntity={noEntity}, setManually={setManually}");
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
                    var size = StructureHelper.API.Generator.GetStructureDimensions(path, mod);
                    bool inBounds = StructureHelper.API.Generator.IsInBounds(path, mod, pos);
                    mod.Logger.Info($"[DesertTemple] {name}: size {size.X}x{size.Y}, at {pos.X},{pos.Y}, " +
                                    $"world {Main.maxTilesX}x{Main.maxTilesY}, inBounds: {inBounds}");

                    if (inBounds)
                        StructureHelper.API.Generator.GenerateStructure(path, pos, mod);
                }
                catch (Exception e)
                {
                    mod.Logger.Error($"[DesertTemple] {name} failed", e);
                }

                progress.Set(1f);
            }, weight);
        }

        public override void OnLoad()
        {
            int actuatedNoTile = 0, actuatedWithActuator = 0, actuatedNoActuator = 0;
            int sx = -1, sy = -1;

            for (int i = 0; i < Main.maxTilesX; i++)
            for (int j = 0; j < Main.maxTilesY; j++)
            {
                Tile t = Main.tile[i, j];
                if (!t.IsActuated) continue;

                if (!t.HasTile) actuatedNoTile++;
                else if (t.HasActuator) actuatedWithActuator++;
                else { actuatedNoActuator++; if (sx < 0) { sx = i; sy = j; } }
            }

            Mod.Logger.Info($"[DesertTemple] actuated: noTile={actuatedNoTile}, withActuator={actuatedWithActuator}, " +
                            $"noActuator={actuatedNoActuator} (first at {sx},{sy})");

            int shown = 0;
            for (int i = 0; i < Main.maxTilesX && shown < 3; i++)
            for (int j = 0; j < Main.maxTilesY && shown < 3; j++)
            {
                Tile t = Main.tile[i, j];
                if (!t.HasTile || t.TileType != TileID.LogicSensor) continue;
                if (!TileEntity.ByPosition.TryGetValue(new Point16(i, j), out TileEntity te)) continue;

                var sb = new System.Text.StringBuilder();
                foreach (var f in te.GetType().GetFields(
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic))
                {
                    sb.Append($"{f.Name}={f.GetValue(te)}, ");
                }

                Mod.Logger.Info($"[DesertTemple] sensor {i},{j}: frameX={t.TileFrameX}, frameY={t.TileFrameY}, {sb}");
                shown++;
            }
        }

        // Draws the default status text, then a progress bar if the client can see generation progress.
        // If CurrentGenerationProgress is null on the client (subserver generates the world), only text shows.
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
}
