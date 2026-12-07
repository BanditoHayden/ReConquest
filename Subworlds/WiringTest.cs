using SubworldLibrary;
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.GameContent.Generation;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using Point16 = Terraria.DataStructures.Point16;

namespace ReConquest.Subworlds
{
    // Small flat test world:
    //  - a hand-built circuit (switch -> wire -> actuated blocks) on the left
    //  - your StructureHelper structure on the right
    // If the hand-built circuit works but the structure's wiring doesn't, the wire/actuator
    // data was lost when the structure was saved or generated. If neither works, it's the runtime.
    public class WiringTest : Subworld
    {
        // Change this to whichever structure contains the wiring you want to test.
        private const string StructurePath = "Structures/WiringTest";

        private const int GroundY = 100; // first solid row; air is above it

        public override int Width => 200;
        public override int Height => 150;
        public override bool NormalUpdates => false;
        public override bool ShouldSave => false;
        public override bool NoPlayerSaving => true;

        public override List<GenPass> Tasks => new List<GenPass>
        {
            new PassLegacy("Ground", (progress, _) =>
            {
                progress.Message = "Laying the ground";
                Main.worldSurface = GroundY - 10;
                Main.rockLayer = GroundY + 20;

                // Spawn sits between the hand-built circuit (x ~30-36) and the structure (x 60+).
                Main.spawnTileX = 48;
                Main.spawnTileY = GroundY - 3;

                for (int i = 0; i < Main.maxTilesX; i++)
                {
                    for (int j = GroundY; j < Main.maxTilesY; j++)
                    {
                        Tile t = Main.tile[i, j];
                        t.HasTile = true;
                        t.TileType = TileID.Dirt;
                    }
                }
                progress.Set(1f);
            }, 1f),

            new PassLegacy("Circuit", (progress, _) =>
            {
                progress.Message = "Wiring the test circuit";
                //BuildTestCircuit();
                progress.Set(1f);
            }, 1f),

            new PassLegacy("Structure", (progress, _) =>
            {
                progress.Message = "Placing the structure";
                Mod mod = ModContent.GetInstance<ReConquest>();
                try
                {
                    Point16 size = StructureHelper.API.Generator.GetStructureDimensions(StructurePath, mod);

                    // Bottom of the structure rests on the ground, 60 tiles from the left edge.
                    var pos = new Point16(60, GroundY - size.Y);
                    bool inBounds = StructureHelper.API.Generator.IsInBounds(StructurePath, mod, pos);
                    mod.Logger.Info($"[WiringTest] structure size {size.X}x{size.Y} at {pos.X},{pos.Y}, inBounds: {inBounds}");

                    if (inBounds)
                        StructureHelper.API.Generator.GenerateStructure(StructurePath, pos, mod);
                }
                catch (Exception e)
                {
                    mod.Logger.Error("[WiringTest] structure failed", e);
                }
                progress.Set(1f);
            }, 3f),
        };

        // Switch at (30, y), wire along the row to x = 36, then down a column of three actuated blocks.
        // Flipping the switch should make the blocks passable.
        

       

        public override void OnEnter()
        {
            SubworldSystem.hideUnderworld = true;
        }
    }

    // Type /wiringtest in chat to enter, and again to leave.
    public class WiringTestCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "wiringtest";
        public override string Description => "Enter or leave the wiring test subworld";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            if (SubworldSystem.IsActive<WiringTest>())
                SubworldSystem.Exit();
            else
                SubworldSystem.Enter<WiringTest>();
        }
    }
}
