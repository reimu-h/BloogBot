using BloogBot.Game;
using BloogBot.Game.Enums;
using BloogBot.Game.Objects;
using StreamJsonRpc;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

namespace BloogBot.UI
{
    // Stateless JSON-RPC 2.0 service hosted inside WoW.exe over a Named Pipe and an optional
    // TCP socket. All game reads and native calls run on WoW's main thread via ThreadSynchronizer.
    internal class BotService
    {
        readonly MainViewModel mainViewModel;
        readonly int processId;
        readonly int tcpPort;
        readonly string pipeName;

        BotService(MainViewModel mainViewModel, int tcpPort, string pipeName)
        {
            this.mainViewModel = mainViewModel;
            processId = Process.GetCurrentProcess().Id;
            this.tcpPort = tcpPort;
            this.pipeName = pipeName;
        }

        public Task<string> Start()
        {
            mainViewModel.RpcLogin();
            return Task.FromResult("ok");
        }

        // Stops BloogBot's built-in solo state machine so it does not conflict with external control.
        public Task<string> StopBot()
        {
            mainViewModel.RpcStop();
            return Task.FromResult("ok");
        }

        public async Task<string> Ping()
        {
            // Run something on the main thread to make sure that our message loop is working.
            return await Task.Run(() => ThreadSynchronizer.RunOnMainThread(() =>
            {
                return "ok";
            }));
        }

        public Task<bool> IsRunning()
        {
            return Task.FromResult(mainViewModel.CurrentBot != null && mainViewModel.CurrentBot.Running());
        }

        public Task<BotStatusDto> GetStatus()
        {
            return Task.Run(() => ThreadSynchronizer.RunOnMainThread(() =>
            {
                var loggedIn = ObjectManager.RefreshPlayer() && ObjectManager.Player != null;
                var player = loggedIn ? ObjectManager.Player : null;

                return new BotStatusDto
                {
                    ProcessId = processId,
                    ClientVersion = ClientHelper.ClientVersion.ToString(),
                    IsLoggedIn = loggedIn,
                    IsBotRunning = mainViewModel.CurrentBot != null && mainViewModel.CurrentBot.Running(),
                    CurrentBotName = mainViewModel.CurrentBot?.Name ?? string.Empty,
                    PlayerGuid = player?.Guid ?? 0,
                    PlayerGuidHex = FormatGuidHex(player?.Guid ?? 0),
                    PlayerName = player?.Name ?? string.Empty,
                    PlayerClass = player != null ? player.Class.ToString() : string.Empty,
                    PlayerLevel = player?.Level ?? 0,
                    MapId = loggedIn ? ObjectManager.MapId : 0,
                    ZoneText = loggedIn ? ObjectManager.ZoneText : string.Empty,
                    TcpPort = tcpPort,
                    PipeName = pipeName ?? string.Empty
                };
            }));
        }

        // Rescans the local player's spellbook in memory and returns spellName -> rankSpellIds.
        public Task<Dictionary<string, int[]>> RefreshSpells()
        {
            return Task.Run(() => ThreadSynchronizer.RunOnMainThread(() =>
            {
                if (!ObjectManager.RefreshPlayer() || ObjectManager.Player == null)
                {
                    return new Dictionary<string, int[]>();
                }

                ObjectManager.Player.RefreshSpells();
                return new Dictionary<string, int[]>(ObjectManager.Player.PlayerSpells);
            }));
        }

        // Enumerates visible objects on the main thread and returns a single-frame world snapshot.
        public Task<GameStateSnapshotDto> GetStateSnapshot(SnapshotRequest request = null)
        {
            return Task.Run(() => ThreadSynchronizer.RunOnMainThread(() =>
                BuildSnapshotOnMainThread(request)));
        }

        public Task<RpcActionResultDto> AntiAfk()
        {
            return ExecuteSingleAsync(new RpcCommandDto { Command = "AntiAfk" });
        }

        // Faces toward (x, y, z) and engages ControlBits.Front.
        public Task<RpcActionResultDto> MoveToward(float x, float y, float z)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "MoveToward",
                X = x,
                Y = y,
                Z = z
            });
        }

        public Task<RpcActionResultDto> FacePosition(float x, float y, float z)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "FacePosition",
                X = x,
                Y = y,
                Z = z
            });
        }

        public Task<RpcActionResultDto> SetFacing(float radians)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "SetFacing",
                Facing = radians
            });
        }

        public Task<RpcActionResultDto> SetControlBits(int bits, bool enabled)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "SetControlBits",
                ControlBits = bits,
                Enabled = enabled
            });
        }

        public Task<RpcActionResultDto> StopAllMovement()
        {
            return ExecuteSingleAsync(new RpcCommandDto { Command = "StopAllMovement" });
        }

        public Task<RpcActionResultDto> Jump()
        {
            return ExecuteSingleAsync(new RpcCommandDto { Command = "Jump" });
        }

        public Task<RpcActionResultDto> Dismount()
        {
            return ExecuteSingleAsync(new RpcCommandDto { Command = "Dismount" });
        }

        public Task<RpcActionResultDto> SetTarget(ulong guid = 0, string guidHex = null)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "SetTarget",
                Guid = guid,
                GuidHex = guidHex
            });
        }

        // Casts a spell by ID directly onto targetGuid without requiring a target change.
        public Task<RpcActionResultDto> CastSpellById(int spellId, ulong targetGuid = 0, string targetGuidHex = null)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "CastSpellById",
                SpellId = spellId,
                Guid = targetGuid,
                GuidHex = targetGuidHex
            });
        }

        // Casts a ground-targeted AoE spell by ID and clicks terrain at (x, y, z).
        public Task<RpcActionResultDto> CastAtPosition(int spellId, float x, float y, float z)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "CastAtPosition",
                SpellId = spellId,
                X = x,
                Y = y,
                Z = z
            });
        }

        public Task<RpcActionResultDto> CastSpellByNameAtPosition(string spellName, float x, float y, float z)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "CastSpellByNameAtPosition",
                Name = spellName,
                X = x,
                Y = y,
                Z = z
            });
        }

        public Task<RpcActionResultDto> Interact(ulong guid = 0, string guidHex = null)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "Interact",
                Guid = guid,
                GuidHex = guidHex
            });
        }

        public Task<RpcActionResultDto> UseItem(ulong itemGuid = 0, string itemGuidHex = null)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "UseItem",
                Guid = itemGuid,
                GuidHex = itemGuidHex
            });
        }

        public Task<RpcActionResultDto> ReleaseCorpse()
        {
            return ExecuteSingleAsync(new RpcCommandDto { Command = "ReleaseCorpse" });
        }

        public Task<RpcActionResultDto> RetrieveCorpse()
        {
            return ExecuteSingleAsync(new RpcCommandDto { Command = "RetrieveCorpse" });
        }

        // Runs a 3D world raycast; returns true if unobstructed line-of-sight exists.
        public Task<bool> CheckLineOfSight(float x1, float y1, float z1, float x2, float y2, float z2)
        {
            return Task.Run(() => ThreadSynchronizer.RunOnMainThread(() =>
            {
                var hit = Functions.Intersect(new Position(x1, y1, z1), new Position(x2, y2, z2));
                return hit.X == 0f && hit.Y == 0f && hit.Z == 0f;
            }));
        }

        // Computes a Detour/mmaps path via Navigation.dll (uses current MapId when mapId == 0).
        public Task<PositionDto[]> CalculatePath(
            uint mapId,
            float x1,
            float y1,
            float z1,
            float x2,
            float y2,
            float z2,
            bool straightPath = false)
        {
            return Task.Run(() => ThreadSynchronizer.RunOnMainThread(() =>
            {
                var effectiveMapId = mapId != 0 ? mapId : ObjectManager.MapId;
                var path = Navigation.CalculatePath(effectiveMapId, new Position(x1, y1, z1), new Position(x2, y2, z2), straightPath);
                if (path == null || path.Length == 0)
                {
                    return Array.Empty<PositionDto>();
                }

                return path.Select(PositionDto.FromPosition).ToArray();
            }));
        }

        public Task<PositionDto> GetNextWaypoint(
            uint mapId,
            float x1,
            float y1,
            float z1,
            float x2,
            float y2,
            float z2,
            bool straightPath = false)
        {
            return Task.Run(() => ThreadSynchronizer.RunOnMainThread(() =>
            {
                var effectiveMapId = mapId != 0 ? mapId : ObjectManager.MapId;
                var wp = Navigation.GetNextWaypoint(effectiveMapId, new Position(x1, y1, z1), new Position(x2, y2, z2), straightPath);
                return PositionDto.FromPosition(wp);
            }));
        }

        public Task<RpcActionResultDto> ExecuteLua(string luaCode)
        {
            return ExecuteSingleAsync(new RpcCommandDto
            {
                Command = "ExecuteLua",
                LuaCode = luaCode
            });
        }

        // Runs Lua containing "{0}", "{1}", ... output placeholders and returns their UTF-8 string values.
        public Task<string[]> QueryLua(string luaCode)
        {
            return Task.Run(() => ThreadSynchronizer.RunOnMainThread(() =>
            {
                if (string.IsNullOrEmpty(luaCode))
                {
                    return Array.Empty<string>();
                }

                return Functions.LuaCallWithResultUtf8(luaCode, 32768);
            }));
        }

        // Executes an ordered list of primitive commands inside a single main-thread frame.
        public Task<RpcActionResultDto[]> ExecuteBatch(RpcCommandDto[] commands)
        {
            return Task.Run(() => ThreadSynchronizer.RunOnMainThread(() =>
            {
                if (commands == null || commands.Length == 0)
                {
                    return Array.Empty<RpcActionResultDto>();
                }

                var results = new RpcActionResultDto[commands.Length];
                for (var i = 0; i < commands.Length; i++)
                {
                    results[i] = ExecuteCommandOnMainThread(commands[i]);
                }

                return results;
            }));
        }

        Task<RpcActionResultDto> ExecuteSingleAsync(RpcCommandDto command)
        {
            return Task.Run(() => ThreadSynchronizer.RunOnMainThread(() =>
                ExecuteCommandOnMainThread(command)));
        }

        GameStateSnapshotDto BuildSnapshotOnMainThread(SnapshotRequest request)
        {
            var req = request ?? new SnapshotRequest();
            var serverTimeMs = Functions.GetPerformanceCounter();
            var loggedIn = ObjectManager.RefreshForRpc(false) && ObjectManager.Player != null;

            if (!loggedIn)
            {
                return new GameStateSnapshotDto
                {
                    ProcessId = processId,
                    IsLoggedIn = false,
                    ServerTimeMs = serverTimeMs,
                    IsBotRunning = mainViewModel.CurrentBot != null && mainViewModel.CurrentBot.Running(),
                    Units = Array.Empty<UnitSnapshotDto>(),
                    DynamicObjects = Array.Empty<DynamicObjectSnapshotDto>(),
                    GameObjects = Array.Empty<GameObjectSnapshotDto>(),
                    LuaResults = Array.Empty<string>()
                };
            }

            var player = ObjectManager.Player;
            var playerAuras = MapAuras(player.GetAuras());

            SpellCooldownDto[] spellCooldowns = Array.Empty<SpellCooldownDto>();
            if (req.IncludeSpellCooldowns)
            {
                var cdList = new List<SpellCooldownDto>(player.PlayerSpells.Count);
                foreach (var kvp in player.PlayerSpells)
                {
                    if (kvp.Value == null || kvp.Value.Length == 0)
                    {
                        continue;
                    }

                    var maxRankSpellId = kvp.Value[kvp.Value.Length - 1];
                    var remMs = Functions.GetSpellCooldownMs(maxRankSpellId);
                    var cost = ClientHelper.ClientVersion == ClientVersion.Vanilla
                        ? 0
                        : Functions.GetSpellDBEntry(maxRankSpellId).Cost;

                    cdList.Add(new SpellCooldownDto
                    {
                        Name = kvp.Key,
                        SpellId = maxRankSpellId,
                        Cost = cost,
                        CooldownRemainingMs = remMs
                    });
                }
                spellCooldowns = cdList.ToArray();
            }

            Dictionary<string, int[]> knownSpells = null;
            if (req.IncludeKnownSpells)
            {
                knownSpells = new Dictionary<string, int[]>(player.PlayerSpells);
            }

            ItemSummaryDto[] inventoryItems = null;
            if (req.IncludeInventory)
            {
                var itemDtos = new List<ItemSummaryDto>();
                for (var bag = 0; bag < 5; bag++)
                {
                    var maxSlots = 16;
                    if (bag > 0)
                    {
                        var bagGuid = MemoryManager.ReadUlong(IntPtr.Add((IntPtr)MemoryAddresses.LocalPlayerFirstExtraBag, (bag - 1) * 8));
                        var container = bagGuid == 0 ? null : ObjectManager.Containers.FirstOrDefault(c => c.Guid == bagGuid);
                        if (container == null)
                        {
                            continue;
                        }
                        maxSlots = container.Slots;
                    }

                    for (var slot = 0; slot < maxSlots; slot++)
                    {
                        var item = Inventory.GetItem(bag, slot);
                        if (item == null)
                        {
                            continue;
                        }

                        itemDtos.Add(new ItemSummaryDto
                        {
                            Guid = item.Guid,
                            GuidHex = FormatGuidHex(item.Guid),
                            ItemId = item.ItemId,
                            Name = item.Info?.Name ?? string.Empty,
                            StackCount = item.StackCount,
                            Bag = bag,
                            Slot = slot + 1
                        });
                    }
                }
                inventoryItems = itemDtos.ToArray();
            }

            PetSnapshotDto petDto = null;
            if (ObjectManager.Pet != null && ObjectManager.Pet.IsValid)
            {
                var pet = ObjectManager.Pet;
                petDto = new PetSnapshotDto
                {
                    Guid = pet.Guid,
                    GuidHex = FormatGuidHex(pet.Guid),
                    EntryId = pet.EntryId,
                    Name = pet.Name,
                    Health = pet.Health,
                    MaxHealth = pet.MaxHealth,
                    Mana = pet.Mana,
                    MaxMana = pet.MaxMana,
                    TargetGuid = pet.TargetGuid,
                    TargetGuidHex = FormatGuidHex(pet.TargetGuid),
                    Position = PositionDto.FromPosition(pet.Position),
                    Facing = pet.Facing
                };
            }

            var castSpellId = player.CurrentSpellcastId;
            var chanSpellId = player.CurrentChannelingId;

            var playerDto = new LocalPlayerSnapshotDto
            {
                Guid = player.Guid,
                GuidHex = FormatGuidHex(player.Guid),
                Name = player.Name,
                Class = player.Class.ToString(),
                Level = player.Level,
                Position = PositionDto.FromPosition(player.Position),
                Facing = player.Facing,
                Health = player.Health,
                MaxHealth = player.MaxHealth,
                Mana = player.Mana,
                MaxMana = player.MaxMana,
                Rage = player.Rage,
                Energy = player.Energy,
                RunicPower = player.RunicPower,
                TargetGuid = player.TargetGuid,
                TargetGuidHex = FormatGuidHex(player.TargetGuid),
                CorpsePosition = PositionDto.FromPosition(player.CorpsePosition),
                UnitFlags = (uint)player.UnitFlags,
                DynamicFlags = (uint)player.DynamicFlags,
                MovementFlags = (uint)player.MovementFlags,
                IsInCombat = player.IsInCombat,
                IsMoving = player.IsMoving,
                IsMounted = player.IsMounted,
                IsFalling = player.IsFalling,
                IsSwimming = player.IsSwimming,
                IsStunned = player.IsStunned,
                BoundingRadius = player.BoundingRadius,
                CombatReach = player.CombatReach,
                CastingSpellId = castSpellId,
                CastingSpellName = ResolveSpellName(castSpellId),
                CastTargetGuid = player.CastTargetGuid,
                CastTargetGuidHex = FormatGuidHex(player.CastTargetGuid),
                CastStartTimeMs = player.CastStartTimeMs,
                CastEndTimeMs = player.CastEndTimeMs,
                ChannelingSpellId = chanSpellId,
                ChannelingSpellName = ResolveSpellName(chanSpellId),
                ChannelStartTimeMs = player.ChannelStartTimeMs,
                ChannelEndTimeMs = player.ChannelEndTimeMs,
                FreeBagSlots = Inventory.CountFreeSlots(false),
                Auras = playerAuras,
                SpellCooldowns = spellCooldowns,
                KnownSpells = knownSpells,
                InventoryItems = inventoryItems,
                Pet = petDto
            };

            var unitDtos = new List<UnitSnapshotDto>();
            foreach (var unit in ObjectManager.Objects.OfType<WoWUnit>())
            {
                if (unit.Guid == player.Guid || !unit.IsValid)
                {
                    continue;
                }

                var dist = player.Position.DistanceTo(unit.Position);
                if (req.MaxUnitDistance > 0f && dist > req.MaxUnitDistance && unit.Guid != player.TargetGuid)
                {
                    continue;
                }

                var uCastId = unit.CurrentSpellcastId;
                var uChanId = unit.CurrentChannelingId;

                unitDtos.Add(new UnitSnapshotDto
                {
                    Guid = unit.Guid,
                    GuidHex = FormatGuidHex(unit.Guid),
                    EntryId = unit.EntryId,
                    Name = unit.Name,
                    IsPlayer = unit.ObjectType == ObjectType.Player,
                    IsPet = unit.IsPet,
                    SummonedByGuid = unit.SummonedByGuid,
                    SummonedByGuidHex = FormatGuidHex(unit.SummonedByGuid),
                    Position = PositionDto.FromPosition(unit.Position),
                    Facing = unit.Facing,
                    Distance = dist,
                    BoundingRadius = unit.BoundingRadius,
                    CombatReach = unit.CombatReach,
                    PlayerIsBehind = player.IsBehind(unit),
                    Health = unit.Health,
                    MaxHealth = unit.MaxHealth,
                    Mana = unit.Mana,
                    MaxMana = unit.MaxMana,
                    Rage = unit.Rage,
                    Energy = unit.Energy,
                    RunicPower = unit.RunicPower,
                    Level = unit.Level,
                    TargetGuid = unit.TargetGuid,
                    TargetGuidHex = FormatGuidHex(unit.TargetGuid),
                    Reaction = unit.UnitReaction.ToString(),
                    CreatureType = unit.CreatureType.ToString(),
                    CreatureRank = unit.CreatureRank.ToString(),
                    FactionId = unit.FactionId,
                    UnitFlags = (uint)unit.UnitFlags,
                    DynamicFlags = (uint)unit.DynamicFlags,
                    MovementFlags = (uint)unit.MovementFlags,
                    IsInCombat = unit.IsInCombat,
                    NotAttackable = unit.NotAttackable,
                    TappedByOther = unit.TappedByOther,
                    CanBeLooted = unit.CanBeLooted,
                    IsMoving = unit.IsMoving,
                    IsStunned = unit.IsStunned,
                    CastingSpellId = uCastId,
                    CastingSpellName = ResolveSpellName(uCastId),
                    CastTargetGuid = unit.CastTargetGuid,
                    CastTargetGuidHex = FormatGuidHex(unit.CastTargetGuid),
                    CastStartTimeMs = unit.CastStartTimeMs,
                    CastEndTimeMs = unit.CastEndTimeMs,
                    ChannelingSpellId = uChanId,
                    ChannelingSpellName = ResolveSpellName(uChanId),
                    ChannelStartTimeMs = unit.ChannelStartTimeMs,
                    ChannelEndTimeMs = unit.ChannelEndTimeMs,
                    Auras = req.IncludeUnitAuras ? MapAuras(unit.GetAuras()) : Array.Empty<AuraDto>()
                });
            }

            var dynDtos = new List<DynamicObjectSnapshotDto>();
            foreach (var dyn in ObjectManager.DynamicObjects)
            {
                if (!dyn.IsValid)
                {
                    continue;
                }

                var dist = player.Position.DistanceTo(dyn.Position);
                if (req.MaxObjectDistance > 0f && dist > req.MaxObjectDistance)
                {
                    continue;
                }

                dynDtos.Add(new DynamicObjectSnapshotDto
                {
                    Guid = dyn.Guid,
                    GuidHex = FormatGuidHex(dyn.Guid),
                    EntryId = dyn.EntryId,
                    CasterGuid = dyn.CasterGuid,
                    CasterGuidHex = FormatGuidHex(dyn.CasterGuid),
                    SpellId = dyn.SpellId,
                    SpellName = dyn.SpellName,
                    Radius = dyn.Radius,
                    Position = PositionDto.FromPosition(dyn.Position),
                    Distance = dist
                });
            }

            var goDtos = new List<GameObjectSnapshotDto>();
            foreach (var go in ObjectManager.GameObjects)
            {
                if (!go.IsValid)
                {
                    continue;
                }

                var dist = player.Position.DistanceTo(go.Position);
                if (req.MaxObjectDistance > 0f && dist > req.MaxObjectDistance)
                {
                    continue;
                }

                goDtos.Add(new GameObjectSnapshotDto
                {
                    Guid = go.Guid,
                    GuidHex = FormatGuidHex(go.Guid),
                    EntryId = go.EntryId,
                    Name = go.Name,
                    Position = PositionDto.FromPosition(go.Position),
                    Distance = dist
                });
            }

            var luaResults = string.IsNullOrEmpty(req.LuaQuery)
                ? Array.Empty<string>()
                : Functions.LuaCallWithResultUtf8(req.LuaQuery, 32768);

            return new GameStateSnapshotDto
            {
                ProcessId = processId,
                IsLoggedIn = true,
                ServerTimeMs = serverTimeMs,
                MapId = ObjectManager.MapId,
                ZoneText = ObjectManager.ZoneText,
                SubZoneText = ObjectManager.SubZoneText,
                MinimapZoneText = ObjectManager.MinimapZoneText,
                IsBotRunning = mainViewModel.CurrentBot != null && mainViewModel.CurrentBot.Running(),
                Player = playerDto,
                Units = unitDtos.ToArray(),
                DynamicObjects = dynDtos.ToArray(),
                GameObjects = goDtos.ToArray(),
                LuaResults = luaResults
            };
        }

        static RpcActionResultDto ExecuteCommandOnMainThread(RpcCommandDto cmd)
        {
            if (cmd == null || string.IsNullOrWhiteSpace(cmd.Command))
            {
                return new RpcActionResultDto { Ok = false, Error = "Empty command." };
            }

            if (!ObjectManager.RefreshPlayer() || ObjectManager.Player == null)
            {
                return new RpcActionResultDto { Ok = false, Error = "Player not logged in." };
            }

            var player = ObjectManager.Player;
            var guid = ResolveGuid(cmd.Guid, cmd.GuidHex);

            switch (cmd.Command)
            {
                case "AntiAfk":
                    player.AntiAfk();
                    return new RpcActionResultDto { Ok = true };

                case "MoveToward":
                    player.MoveToward(new Position(cmd.X, cmd.Y, cmd.Z));
                    return new RpcActionResultDto { Ok = true };

                case "FacePosition":
                    player.SetFacing(player.GetFacingForPosition(new Position(cmd.X, cmd.Y, cmd.Z)));
                    return new RpcActionResultDto { Ok = true };

                case "SetFacing":
                    player.SetFacing(cmd.Facing);
                    return new RpcActionResultDto { Ok = true };

                case "SetControlBits":
                    if (cmd.Enabled)
                    {
                        player.StartMovement((ControlBits)cmd.ControlBits);
                    }
                    else
                    {
                        player.StopMovement((ControlBits)cmd.ControlBits);
                    }
                    return new RpcActionResultDto { Ok = true };

                case "StopAllMovement":
                    player.StopAllMovement();
                    return new RpcActionResultDto { Ok = true };

                case "Jump":
                    player.Jump();
                    return new RpcActionResultDto { Ok = true };

                case "Dismount":
                    Functions.Dismount(player.Pointer);
                    return new RpcActionResultDto { Ok = true };

                case "SetTarget":
                    Functions.SetTarget(guid);
                    return new RpcActionResultDto { Ok = true };

                case "CastSpellById":
                    if (cmd.SpellId <= 0)
                    {
                        return new RpcActionResultDto { Ok = false, Error = "Invalid SpellId." };
                    }
                    Functions.CastSpellById(cmd.SpellId, guid);
                    return new RpcActionResultDto { Ok = true };

                case "CastAtPosition":
                    if (cmd.SpellId <= 0)
                    {
                        return new RpcActionResultDto { Ok = false, Error = "Invalid SpellId." };
                    }
                    Functions.CastSpellByIdAtPosition(cmd.SpellId, new Position(cmd.X, cmd.Y, cmd.Z));
                    return new RpcActionResultDto { Ok = true };

                case "CastSpellByNameAtPosition":
                    if (string.IsNullOrWhiteSpace(cmd.Name))
                    {
                        return new RpcActionResultDto { Ok = false, Error = "Invalid spell name." };
                    }
                    Functions.CastAtPosition(cmd.Name, new Position(cmd.X, cmd.Y, cmd.Z));
                    return new RpcActionResultDto { Ok = true };

                case "Interact":
                    return InteractOnMainThread(guid);

                case "UseItem":
                    return UseItemOnMainThread(guid);

                case "ReleaseCorpse":
                    player.ReleaseCorpse();
                    return new RpcActionResultDto { Ok = true };

                case "RetrieveCorpse":
                    player.RetrieveCorpse();
                    return new RpcActionResultDto { Ok = true };

                case "ExecuteLua":
                    if (!string.IsNullOrEmpty(cmd.LuaCode))
                    {
                        Functions.LuaCall(cmd.LuaCode);
                    }
                    return new RpcActionResultDto { Ok = true };

                case "QueryLua":
                    var values = string.IsNullOrEmpty(cmd.LuaCode)
                        ? Array.Empty<string>()
                        : Functions.LuaCallWithResultUtf8(cmd.LuaCode, 32768);
                    return new RpcActionResultDto { Ok = true, Values = values };

                default:
                    return new RpcActionResultDto { Ok = false, Error = $"Unknown command '{cmd.Command}'." };
            }
        }

        static RpcActionResultDto InteractOnMainThread(ulong guid)
        {
            if (guid == 0)
            {
                return new RpcActionResultDto { Ok = false, Error = "Invalid GUID." };
            }

            var obj = ObjectManager.AllObjects.FirstOrDefault(o => o.Guid == guid);
            if (obj != null && obj.IsValid)
            {
                obj.Interact();
                return new RpcActionResultDto { Ok = true };
            }

            var ptr = Functions.GetObjectPtr(guid);
            if (ptr == IntPtr.Zero)
            {
                return new RpcActionResultDto { Ok = false, Error = "Object not found." };
            }

            var tempUnit = new WoWUnit(ptr, guid, ObjectType.Unit);
            tempUnit.Interact();
            return new RpcActionResultDto { Ok = true };
        }

        static RpcActionResultDto UseItemOnMainThread(ulong itemGuid)
        {
            if (itemGuid == 0)
            {
                return new RpcActionResultDto { Ok = false, Error = "Invalid item GUID." };
            }

            var itemPtr = Functions.GetObjectPtr(itemGuid);
            if (itemPtr == IntPtr.Zero)
            {
                return new RpcActionResultDto { Ok = false, Error = "Item object not found." };
            }

            Functions.UseItem(itemPtr);
            return new RpcActionResultDto { Ok = true };
        }

        static string ResolveSpellName(int spellId)
        {
            if (spellId <= 0 || ClientHelper.ClientVersion == ClientVersion.Vanilla)
            {
                return string.Empty;
            }

            return Functions.GetSpellDBEntry(spellId)?.Name ?? string.Empty;
        }

        static AuraDto[] MapAuras(IList<AuraInfo> auras)
        {
            if (auras == null || auras.Count == 0)
            {
                return Array.Empty<AuraDto>();
            }

            var arr = new AuraDto[auras.Count];
            for (var i = 0; i < auras.Count; i++)
            {
                var a = auras[i];
                arr[i] = new AuraDto
                {
                    SpellId = a.SpellId,
                    Name = a.Name,
                    DispelType = a.DispelType,
                    Mechanic = a.Mechanic,
                    CreatorGuid = a.CreatorGuid,
                    CreatorGuidHex = FormatGuidHex(a.CreatorGuid),
                    StackCount = a.StackCount,
                    DurationMs = a.DurationMs,
                    EndTimeMs = a.EndTimeMs,
                    RemainingMs = a.RemainingMs,
                    Flags = a.Flags,
                    IsHarmful = a.IsHarmful,
                    IsActive = a.IsActive,
                    IsPassive = a.IsPassive
                };
            }

            return arr;
        }

        static string FormatGuidHex(ulong guid)
        {
            return "0x" + guid.ToString("X16");
        }

        static ulong ResolveGuid(ulong guid, string guidHex)
        {
            if (guid != 0)
            {
                return guid;
            }

            if (string.IsNullOrWhiteSpace(guidHex))
            {
                return 0;
            }

            var trimmed = guidHex.Trim();
            if (trimmed.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                if (ulong.TryParse(trimmed.Substring(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong hexVal))
                {
                    return hexVal;
                }
            }
            else if (ulong.TryParse(trimmed, NumberStyles.Integer, CultureInfo.InvariantCulture, out ulong decVal))
            {
                return decVal;
            }

            return 0;
        }

        public static async Task Run(MainViewModel mainViewModel)
        {
            var settings = mainViewModel.BotSettings;
            var configuredPipe = settings?.RpcPipeName;
            var activePipe = string.IsNullOrWhiteSpace(configuredPipe) ? "BloogBotPipe" : configuredPipe.Trim();
            var rpcPort = settings?.RpcPort ?? 0;
            var bindAddress = settings?.RpcBindAddress;

            var tasks = new List<Task>
            {
                RunNamedPipeServerAsync(mainViewModel, activePipe, string.IsNullOrWhiteSpace(configuredPipe), rpcPort)
            };

            if (rpcPort > 0)
            {
                tasks.Add(RunTcpServerAsync(mainViewModel, bindAddress, rpcPort, activePipe));
            }

            await Task.WhenAll(tasks);
        }

        static async Task RunNamedPipeServerAsync(
            MainViewModel mainViewModel,
            string initialPipeName,
            bool allowPidFallback,
            int tcpPort)
        {
            var currentPipeName = initialPipeName;

            while (true)
            {
                NamedPipeServerStream serverStream = null;
                try
                {
                    serverStream = new NamedPipeServerStream(
                        currentPipeName,
                        PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous);
                }
                catch (IOException) when (allowPidFallback && currentPipeName == "BloogBotPipe")
                {
                    currentPipeName = $"BloogBotPipe_{Process.GetCurrentProcess().Id}";
                    Logger.Log($"Default BloogBotPipe in use; falling back to named pipe '{currentPipeName}'.");
                    continue;
                }
                catch (UnauthorizedAccessException) when (allowPidFallback && currentPipeName == "BloogBotPipe")
                {
                    currentPipeName = $"BloogBotPipe_{Process.GetCurrentProcess().Id}";
                    Logger.Log($"Default BloogBotPipe in use; falling back to named pipe '{currentPipeName}'.");
                    continue;
                }
                catch (Exception e)
                {
                    Logger.Log(e);
                    await Task.Delay(1000);
                    continue;
                }

                try
                {
                    await serverStream.WaitForConnectionAsync();
                    _ = HandleRpcSessionAsync(serverStream, mainViewModel, tcpPort, currentPipeName);
                }
                catch (Exception e)
                {
                    serverStream.Dispose();
                    Logger.Log(e);
                    await Task.Delay(500);
                }
            }
        }

        static async Task RunTcpServerAsync(
            MainViewModel mainViewModel,
            string bindAddress,
            int port,
            string pipeName)
        {
            IPAddress ipAddress = IPAddress.Any;
            if (!string.IsNullOrWhiteSpace(bindAddress) && bindAddress.Trim() != "0.0.0.0")
            {
                if (!IPAddress.TryParse(bindAddress.Trim(), out ipAddress))
                {
                    Logger.Log($"Invalid RpcBindAddress '{bindAddress}', defaulting to 0.0.0.0.");
                    ipAddress = IPAddress.Any;
                }
            }

            TcpListener listener;
            try
            {
                listener = new TcpListener(ipAddress, port);
                listener.Start();
                Logger.Log($"RPC TCP server listening on {ipAddress}:{port}");
            }
            catch (Exception e)
            {
                Logger.Log(e);
                return;
            }

            while (true)
            {
                try
                {
                    var client = await listener.AcceptTcpClientAsync();
                    client.NoDelay = true;
                    _ = HandleTcpClientAsync(client, mainViewModel, port, pipeName);
                }
                catch (Exception e)
                {
                    Logger.Log(e);
                    await Task.Delay(500);
                }
            }
        }

        static async Task HandleTcpClientAsync(
            TcpClient client,
            MainViewModel mainViewModel,
            int tcpPort,
            string pipeName)
        {
            using (client)
            using (var networkStream = client.GetStream())
            {
                await HandleRpcSessionAsync(networkStream, mainViewModel, tcpPort, pipeName);
            }
        }

        static async Task HandleRpcSessionAsync(
            Stream stream,
            MainViewModel mainViewModel,
            int tcpPort,
            string pipeName)
        {
            using (stream)
            {
                try
                {
                    var botService = new BotService(mainViewModel, tcpPort, pipeName);
                    using (var jsonRpc = JsonRpc.Attach(stream, botService))
                    {
                        await jsonRpc.Completion;
                    }
                }
                catch (Exception e)
                {
                    Logger.Log(e);
                }
            }
        }
    }
}
