using SubworldLibrary;
using System;
using System.Collections.Generic;
using System.Text;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent.Tile_Entities;
using Terraria.ID;
using Terraria.ModLoader;

namespace ReConquest.Subworlds
{
    internal class SubworldSystems : ModSystem
    {
        private int lastInactive = -1, lastOn = -1;
        public override void PreUpdateWorld()
        {

            bool active = SubworldSystem.IsActive<DesertTemple>()
                       || SubworldSystem.IsActive<WiringTest>();

            if (Main.GameUpdateCount % 60 == 0)
                Mod.Logger.Info($"[SubworldSystems] PreUpdateWorld netMode={Main.netMode} active={active}");

            if (!active)
                return;
            if (Main.GameUpdateCount % 30 == 0)
            {
                int inactive = 0, sensorsOn = 0;
                for (int i = 0; i < Main.maxTilesX; i++)
                    for (int j = 0; j < Main.maxTilesY; j++)
                    {
                        Tile t = Main.tile[i, j];
                        if (t.HasTile && t.HasActuator && t.IsActuated) inactive++;
                    }
                foreach (TileEntity te in TileEntity.ByID.Values)
                    if (te is TELogicSensor s && s.On) sensorsOn++;

                if (inactive != lastInactive || sensorsOn != lastOn)
                {
                    Mod.Logger.Info($"[Wiring] switched-off actuated blocks={inactive}, sensors on={sensorsOn}");
                    lastInactive = inactive;
                    lastOn = sensorsOn;
                }
            }
            Wiring.UpdateMech();

            TileEntity.UpdateStart();
            foreach (TileEntity te in TileEntity.ByID.Values)
                te.Update();
            TileEntity.UpdateEnd();

            if (++Liquid.skipCount > 1)
            {
                Liquid.UpdateLiquid();
                Liquid.skipCount = 0;
            }

            for (int n = 0; n < 20; n++)
            {
                int i = Main.rand.Next(10, Main.maxTilesX - 10);
                int j = Main.rand.Next(10, Main.maxTilesY - 10);
                TileLoader.GetTile(Main.tile[i, j].TileType)?.RandomUpdate(i, j);
            }
        }
    }
    public class SubworldNPC : GlobalNPC
    {

        public override void EditSpawnPool(IDictionary<int, float> pool, NPCSpawnInfo spawnInfo)
        {
            if (SubworldSystem.IsActive<DesertTemple>())
            {
                pool.Clear();
               
            }
        }
        public override void EditSpawnRate(Player player, ref int spawnRate, ref int maxSpawns)
        {
            base.EditSpawnRate(player, ref spawnRate, ref maxSpawns);
        }
    }

    public class SensorInfoCommand : ModCommand
    {
        public override CommandType Type => CommandType.Chat;
        public override string Command => "sensorinfo";

        public override void Action(CommandCaller caller, string input, string[] args)
        {
            int px = (int)(caller.Player.Center.X / 16f), py = (int)(caller.Player.Center.Y / 16f);
            foreach (var kv in TileEntity.ByPosition)
            {
                if (kv.Value.GetType().Name != "TELogicSensor") continue;
                if (Math.Abs(kv.Key.X - px) >= 15 || Math.Abs(kv.Key.Y - py) >= 15) continue;

                Tile t = Main.tile[kv.Key.X, kv.Key.Y];
                var sb = new System.Text.StringBuilder();
                foreach (var f in kv.Value.GetType().GetFields(
                    System.Reflection.BindingFlags.Instance |
                    System.Reflection.BindingFlags.Public |
                    System.Reflection.BindingFlags.NonPublic))
                {
                    sb.Append($"{f.Name}={f.GetValue(kv.Value)}, ");
                }

                Mod.Logger.Info($"[SensorInfo] {kv.Key.X},{kv.Key.Y}: frameX={t.TileFrameX}, frameY={t.TileFrameY}, {sb}");
            }
        }
    }
}
