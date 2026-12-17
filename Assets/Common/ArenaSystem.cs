using Microsoft.Xna.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.Graphics;
using Terraria.Graphics.CameraModifiers;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.UI;
using static ReConquest.Assets.Common.CinematicSystem;

namespace ReConquest.Assets.Common
{
    // Sample Activation Method (works in singleplayer and multiplayer)
    //
    // ArenaSpawnInfo info = new ArenaSpawnInfo(new List<int[]>(), 0);                            <- new spawn info
    // info.Enemies.Add(new int[] { NPCID.Zombie, NPCID.Zombie, NPCID.Zombie, NPCID.Zombie });    <- wave 1
    // info.Enemies.Add(new int[] { NPCID.Skeleton, NPCID.Skeleton });                            <- wave 2 (any number of waves)
    // ModContent.GetInstance<ArenaSystem>().RequestActivate(player.Bottom, info,
    //     new Vector2[] { player.Center + Vector2.UnitX * 150, player.Center - Vector2.UnitX * 150 }, 50 * 16, 50 * 16);


    public static class ArenaPackets
    {
        public const byte Activate = 1;
        public const byte State = 2;
        public const byte Remaining = 4;
    }

    public class ArenaSystem : ModSystem
    {
        private const int WaveDelay = 360;
        private const int SpawnDelay = 20;
        private const int MaxDuration = 6000;
        private bool isActive = false;
        private Vector2 arenaCenter;
        private Vector2 cameraFocus;
        private Rectangle arenaArea;
        private int timer = 0;

        private int maxEnemies = 3;
        private ArenaSpawnInfo spawnInfo;
        private Vector2[] spawnPoints;
        private readonly List<int> NPCs = new List<int>();
        private int currentWave = 0;
        private int SpawnQueueIndex = 0;
        private int spawnTimer = 0;
        private int spawnLocation = 0;
        private bool wavesCompleted = false;
        private int lastRemaining = -1;
        public static event Action<bool> ArenaEnded;
        public bool Active => isActive;
        public Rectangle Area => arenaArea;


        private void WriteState(BinaryWriter writer)
        {
            writer.Write(isActive);
            writer.Write(arenaCenter.X);
            writer.Write(arenaCenter.Y);
            writer.Write(arenaArea.Width);
            writer.Write(arenaArea.Height);
            writer.Write(cameraFocus.X);
            writer.Write(cameraFocus.Y);
            writer.Write(wavesCompleted);
        }

        private void ReadState(BinaryReader reader, bool playIntro)
        {
            bool active = reader.ReadBoolean();
            Vector2 center = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            int width = reader.ReadInt32();
            int height = reader.ReadInt32();
            cameraFocus = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            bool completed = reader.ReadBoolean();

            bool starting = active && !isActive;
            bool ending = !active && isActive;

            isActive = active;
            SetArea(center, width, height);
            if (starting)
            {
                timer = 0;
                if (playIntro) StartClientEffects();
            }
            if (ending)
                ArenaEnded?.Invoke(completed);
        }

        public override void NetSend(BinaryWriter writer) => WriteState(writer);
        public override void NetReceive(BinaryReader reader) => ReadState(reader, false);

        public void ReceiveState(BinaryReader reader) => ReadState(reader, true);

        private void BroadcastState()
        {
            if (Main.netMode != NetmodeID.Server) return;
            ModPacket packet = Mod.GetPacket();
            packet.Write(ArenaPackets.State);
            WriteState(packet);
            packet.Send();
        }

        public void ReceiveActivate(BinaryReader reader)
        {
            Vector2 center = new Vector2(reader.ReadSingle(), reader.ReadSingle());
            int width = reader.ReadInt32();
            int height = reader.ReadInt32();
            int maxEnemies = reader.ReadInt32();
            Vector2? focus = reader.ReadBoolean() ? new Vector2(reader.ReadSingle(), reader.ReadSingle()) : (Vector2?)null;

            int waveCount = Math.Clamp(reader.ReadInt32(), 0, 64);
            var waves = new List<int[]>(waveCount);
            for (int w = 0; w < waveCount; w++)
            {
                int len = Math.Clamp(reader.ReadInt32(), 0, 256);
                int[] wave = new int[len];
                for (int k = 0; k < len; k++) wave[k] = reader.ReadInt32();
                waves.Add(wave);
            }

            int spawnerCount = Math.Clamp(reader.ReadInt32(), 0, 64);
            Vector2[] spawners = new Vector2[spawnerCount];
            for (int s = 0; s < spawnerCount; s++)
                spawners[s] = new Vector2(reader.ReadSingle(), reader.ReadSingle());

            if (isActive)
                return;

            ActivateArena(center, new ArenaSpawnInfo(waves, 0), spawners, width, height, null, maxEnemies, focus);
        }


        public void RequestActivate(Vector2 center, ArenaSpawnInfo info, Vector2[] spawners = null, int width = 0, int height = 0, int maxEnemies = 3, Vector2? cameraFocus = null)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                ActivateArena(center, info, spawners, width, height, null, maxEnemies, cameraFocus);
                return;
            }

            ModPacket packet = Mod.GetPacket();
            packet.Write(ArenaPackets.Activate);
            packet.Write(center.X);
            packet.Write(center.Y);
            packet.Write(width);
            packet.Write(height);
            packet.Write(maxEnemies);
            packet.Write(cameraFocus.HasValue);
            if (cameraFocus.HasValue)
            {
                packet.Write(cameraFocus.Value.X);
                packet.Write(cameraFocus.Value.Y);
            }

            var waves = info.Enemies ?? new List<int[]>();
            packet.Write(waves.Count);
            foreach (int[] wave in waves)
            {
                packet.Write(wave.Length);
                foreach (int id in wave) packet.Write(id);
            }

            spawners ??= new[] { center };
            packet.Write(spawners.Length);
            foreach (Vector2 s in spawners)
            {
                packet.Write(s.X);
                packet.Write(s.Y);
            }
            packet.Send();
        }


        private void SetArea(Vector2 center, int width, int height)
        {
            arenaCenter = center;
            arenaArea = new Rectangle((int)(center.X - width / 2f), (int)(center.Y - height / 2f), width, height);
        }

        private void StartClientEffects()
        {
            if (Main.dedServ) return;
            SoundEngine.PlaySound(new SoundStyle("ReConquest/Assets/Sounds/ArenaOpen")
            {
                Volume = 0.5f,
                PitchVariance = 0.1f
            }, arenaCenter);
            Rectangle rect = Main.LocalPlayer.getRect();
            rect.Y -= 60;
            CombatText.NewText(rect, Color.Red, "The arena begins!", dramatic: true);
        }


        private static bool IsArenaEnemy(int index)
        {
            if (index < 0 || index >= Main.maxNPCs) return false;
            NPC npc = Main.npc[index];
            return npc.active && npc.TryGetGlobalNPC(out ArenaNPC arena) && arena.isArenaEnemy;
        }

        private void UpdateSpawning()
        {
            if (spawnInfo.numWaves == 0 || spawnPoints == null || spawnPoints.Length == 0)
                return;

            NPCs.RemoveAll(i =>
            {
                if (IsArenaEnemy(i))
                    return false;
                NPC n = Main.npc[i];
                string msg = "[Arena] dropped slot " + i + " type=" + n.type + " name=" + n.FullName + " active=" + n.active + " life=" + n.life + " timeLeft=" + n.timeLeft;
                Mod.Logger.Info(msg);
                if (Main.netMode != NetmodeID.Server)
                    Main.NewText(msg, Color.Yellow);
                return true;
            });

            if (spawnTimer > 0)
            {
                spawnTimer--;
                return;
            }

            int[] wave = spawnInfo.Enemies[currentWave];

            if (SpawnQueueIndex < wave.Length)
            {
                if (maxEnemies >= 0 && NPCs.Count >= maxEnemies)
                    return;

                int type = wave[SpawnQueueIndex];
                Vector2 pos = spawnPoints[spawnLocation % spawnPoints.Length];
                int height = ContentSamples.NpcsByNetId.TryGetValue(type, out NPC sample) ? sample.height : 0;

                // NewNPC's Y is the npc's bottom, so this centers it on the spawn point
                int index = NPC.NewNPC(new FromArena(), (int)pos.X, (int)pos.Y + height / 2, type);
                if (index >= Main.maxNPCs)
                {
                    spawnTimer = 60;
                    return;
                }

                NPCs.Add(index);
                SpawnQueueIndex++;
                spawnLocation = (spawnLocation + 1) % spawnPoints.Length;
                spawnTimer = SpawnDelay;
            }
            else if (NPCs.Count == 0)
            {
                if (currentWave >= spawnInfo.numWaves - 1)
                    wavesCompleted = true;
                else
                    QueueNextWave();
            }
        }

        private void QueueNextWave()
        {
            spawnTimer = WaveDelay;
            currentWave++;
            SpawnQueueIndex = 0;
        }
        private int CountRemaining()
        {
            int remaining = NPCs.Count;
            for (int w = currentWave; w < spawnInfo.numWaves; w++)
                remaining += spawnInfo.Enemies[w].Length - (w == currentWave ? SpawnQueueIndex : 0);
            return remaining;
        }

        private void AnnounceRemaining()
        {
            if (spawnInfo.numWaves == 0)
                return;

            int remaining = CountRemaining();
            if (remaining == lastRemaining)
                return;
            lastRemaining = remaining;

            if (Main.netMode == NetmodeID.Server)
            {
                ModPacket packet = Mod.GetPacket();
                packet.Write(ArenaPackets.Remaining);
                packet.Write((short)remaining);
                packet.Send();
            }
            else
            {
                ShowRemainingText(remaining);
            }
        }
        public void ReceiveRemaining(BinaryReader reader) => ShowRemainingText(reader.ReadInt16());
        private static void ShowRemainingText(int remaining)
        {
            if (Main.dedServ) return;

            string text = remaining == 0 ? "Arena cleared!"
                        : remaining == 1 ? "1 enemy left"
                        : remaining + " enemies left";
            Color color = remaining == 0 ? Color.LimeGreen : Color.Orange;

            CombatText.NewText(Main.LocalPlayer.getRect(), color, text, dramatic: remaining == 0);
        }

        public void ActivateArena(Vector2 ArenaCenter, ArenaSpawnInfo spawns, Vector2[] spawners = null, int width = 0, int height = 0, Point[] wires = null, int maxEnemies = 3, Vector2? cameraFocus = null)
        {
            if (Main.netMode == NetmodeID.MultiplayerClient)
            {
                RequestActivate(ArenaCenter, spawns, spawners, width, height, maxEnemies, cameraFocus);
                return;
            }

            if (isActive)
                closeArena(); 

            spawnInfo = spawns;
            spawnPoints = (spawners == null || spawners.Length == 0) ? new[] { ArenaCenter } : spawners;
            this.maxEnemies = maxEnemies;
            SetArea(ArenaCenter, width, height);
            this.cameraFocus = cameraFocus ?? ArenaCenter;

            NPCs.Clear();
            currentWave = 0;
            SpawnQueueIndex = 0;
            spawnTimer = 0;
            spawnLocation = 0;
            wavesCompleted = false;
            lastRemaining = -1;
            timer = 0;
            isActive = true;

            BroadcastState();
            StartClientEffects();
        }

        public override void PreUpdateWorld()
        {
            if (!isActive)
                return;

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                UpdateSpawning();
                AnnounceRemaining();

                if (AllPlayersDead())
                {
                    closeArena();
                    return;
                }

                if (wavesCompleted || timer >= MaxDuration)
                {
                    string msg = "[Arena] closing: wavesCompleted=" + wavesCompleted + " timer=" + timer + " wave=" + currentWave + "/" + spawnInfo.numWaves + " queue=" + SpawnQueueIndex + " tracked=" + NPCs.Count;
                    Mod.Logger.Info(msg);
                    if (Main.netMode != NetmodeID.Server)
                        Main.NewText(msg, Color.Yellow);
                    closeArena();
                }
            }

            timer++;
        }

        private static bool AllPlayersDead()
        {
            bool any = false;
            for (int i = 0; i < Main.maxPlayers; i++)
            {
                Player p = Main.player[i];
                if (!p.active)
                    continue;
                any = true;
                if (!p.dead)
                    return false;
            }
            return any;
        }

        public void closeArena()
        {
            bool wasActive = isActive;
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                foreach (int i in NPCs)
                {
                    if (!IsArenaEnemy(i)) continue;
                    if (Main.npc[i].TryGetGlobalNPC(out ArenaNPC arenaNpc))
                        arenaNpc.suppressLoot = true;  
                    Main.npc[i].StrikeInstantKill();
                    if (Main.netMode == NetmodeID.Server)
                        NetMessage.SendData(MessageID.SyncNPC, number: i);
                }
            }

            NPCs.Clear();
            currentWave = 0;
            SpawnQueueIndex = 0;
            spawnTimer = 0;
            isActive = false;
            BroadcastState();

            if (wasActive)
                ArenaEnded?.Invoke(wavesCompleted);
        }

        public override void OnWorldUnload()
        {
            isActive = false;
            NPCs.Clear();
            currentWave = 0;
            SpawnQueueIndex = 0;
            spawnTimer = 0;
            wavesCompleted = false;
            timer = 0;
            lastRemaining = -1;
        }
    }

    public class ArenaPlayer : ModPlayer
    {
        public bool inArena = false;
        public bool cinematic = false;

        public override void PostUpdate()
        {
            var arena = ModContent.GetInstance<ArenaSystem>();
            inArena = arena != null && arena.Active && arena.Area.Contains(Player.Center.ToPoint());
        }
    }

    public class ArenaNPC : GlobalNPC
    {
        public bool isArenaEnemy;
        public bool suppressLoot;  
        public override bool InstancePerEntity => true;
        private bool Cloud;

        public override void OnSpawn(NPC npc, IEntitySource source)
        {
            if (source != null && source.Context == "ReConquest/ArenaEnemy")
            {
                isArenaEnemy = true;
                npc.dontCountMe = true;
            }
        }
        public override void SendExtraAI(NPC npc, BitWriter bitWriter, BinaryWriter binaryWriter)
        {
            bitWriter.WriteBit(isArenaEnemy);
        }

        public override void ReceiveExtraAI(NPC npc, BitReader bitReader, BinaryReader binaryReader)
        {
            isArenaEnemy = bitReader.ReadBit();
        }
        public override bool PreKill(NPC npc) => !suppressLoot;
        public override void PostAI(NPC npc)
        {
            if (!isArenaEnemy || Cloud || Main.dedServ)
                return;
            Cloud = true;
            SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.8f, Pitch = -0.4f, MaxInstances = 4 }, npc.Center);

            for (int i = 0; i < 20; i++)
            {
                Dust d = Dust.NewDustDirect(npc.position, npc.width, npc.height, DustID.Smoke, 0f, 0f, 100, default, 1.5f);
                d.velocity = Main.rand.NextVector2Circular(3f, 3f);
                d.noGravity = true;
            }
        }
        public override bool CheckActive(NPC npc)
        {
            if (isArenaEnemy)
                return false; // never despawn
            return base.CheckActive(npc);
        }
    }

    public class FromArena : IEntitySource
    {
        public string Context => "ReConquest/ArenaEnemy";
    }


    public struct ArenaSpawnInfo
    {
        public List<int[]> Enemies;
        public float waveTime;


        public int numWaves => Enemies?.Count ?? 0;

        public ArenaSpawnInfo(List<int[]> enemies, float wavetime)
        {
            Enemies = enemies ?? new List<int[]>();
            waveTime = wavetime;
        }

        public static ArenaSpawnInfo none => new ArenaSpawnInfo(new List<int[]>(), 0); 
    }

    [Autoload(Side = ModSide.Client)]
    public class CinematicSystem : ModSystem
    {
        private int UIHideTimer;
        private Vector2 oldMouseScreen;
        private int stillCursor;

        public override void PostUpdatePlayers()
        {
            if (Main.MouseScreen == oldMouseScreen)
                stillCursor++;
            else
                stillCursor = 0;
            oldMouseScreen = Main.MouseScreen;
        }

        public override void UpdateUI(GameTime gameTime)
        {
            if (UIHideTimer > 0)
                --UIHideTimer;
        }

        public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
        {
            if (UIHideTimer == 0)
                return;

            foreach (var layer in layers)
            {
                string name = layer.Name;

                if (name == "Vanilla: Cursor")
                {
                    if (stillCursor > 60) layer.Active = false;
                    continue;
                }

                if (name == "Vanilla: Ingame Options" || name == "Vanilla: Settings Button" || name.StartsWith("Vanilla: Interface Logic"))
                    continue;

                layer.Active = false;
            }
        }


        public void PanCamera(Vector2 startPosition, Vector2 endPostion, int framesToEnd, int FramesToRest, int FramesToReturn, EasingStyle style, bool hideUI = false)
        {
            if (hideUI && UIHideTimer != -1) // -1 = hidden indefinitely, leave it
                UIHideTimer = Math.Max(UIHideTimer, framesToEnd + FramesToRest + FramesToReturn);

            var modifier = new PanCameraModifier(startPosition - Main.screenPosition, endPostion - Main.screenPosition, framesToEnd, FramesToReturn, FramesToRest, style, FullName);
            Main.instance.CameraModifiers.Add(modifier);
        }

        public void ShakeCamera(Vector2 start, float strength, int frames)
        {
            PunchCameraModifier modifier = new PunchCameraModifier(start, (Main.rand.NextFloat() * ((float)Math.PI * 2f)).ToRotationVector2(), strength, 6f, frames, 1000f, FullName);
            Main.instance.CameraModifiers.Add(modifier);
        }


        public void HideAllUI(int duration = -1)
        {
            UIHideTimer = duration;
        }

        public void ShowAllUI()
        {
            UIHideTimer = 0;
        }


        public enum EasingStyle
        {
            linear,
            easeIn,
            easeOut,
            easeInOut,
        }
    }

    public class PanCameraModifier : ICameraModifier
    {
        private int _goFrames;
        private int _returnFrames;
        private int _framesLasted;
        private int _focusFrames;
        private EasingStyle _style;
        private Vector2 _startPosition;
        private Vector2 _endPosition;

        public string UniqueIdentity { get; private set; }

        public bool Finished { get; private set; }

        public PanCameraModifier(Vector2 startPosition, Vector2 endPosition, int goFrames, int returnFrames, int focusFrames, EasingStyle style = EasingStyle.linear, string uniqueIdentity = null)
        {
            _startPosition = startPosition;
            _endPosition = endPosition;
            _goFrames = goFrames;
            _returnFrames = returnFrames;
            _focusFrames = focusFrames;
            _style = style;

            UniqueIdentity = uniqueIdentity;
        }

        public float Ease(float value)
        {
            value = MathHelper.Clamp(value, 0f, 1f);
            switch (_style)
            {
                case EasingStyle.easeIn:
                    return value * value;
                case EasingStyle.easeOut:
                    return 1f - (1f - value) * (1f - value);
                case EasingStyle.easeInOut:
                    if (value <= 0.5f)
                        return 2.0f * value * value;
                    value -= 0.5f;
                    return 2.0f * value * (1.0f - value) + 0.5f;
                default:
                    return value;
            }
        }

        public void Update(ref CameraInfo cameraInfo)
        {
            Vector2 direction = _startPosition.DirectionTo(_endPosition);
            float distance = _startPosition.Distance(_endPosition);
            float num1 = Ease((float)_framesLasted / Math.Max(_goFrames, 1));
            float num2 = 1 - Ease((float)(_framesLasted - _goFrames - _focusFrames) / Math.Max(_returnFrames, 1));
            ref Vector2 cameraPosition = ref cameraInfo.CameraPosition;

            if (_framesLasted <= _goFrames)
                cameraPosition += direction * distance * num1;
            else if (_framesLasted <= _goFrames + _focusFrames)
                cameraPosition += direction * distance;
            else
                cameraPosition += direction * distance * num2;

            _framesLasted++;
            if (_framesLasted >= _goFrames + _focusFrames + _returnFrames)
                Finished = true;
        }
    }
}
