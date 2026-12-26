using BloogBot.Game;
using System.Collections.Generic;

namespace BloogBot.UI
{
    public class PositionDto
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }

        public Position ToPosition()
        {
            return new Position(X, Y, Z);
        }

        public static PositionDto FromPosition(Position pos)
        {
            if (pos == null)
            {
                return new PositionDto();
            }

            return new PositionDto
            {
                X = pos.X,
                Y = pos.Y,
                Z = pos.Z
            };
        }
    }

    public class BotStatusDto
    {
        public int ProcessId { get; set; }
        public string ClientVersion { get; set; }
        public bool IsLoggedIn { get; set; }
        public bool IsBotRunning { get; set; }
        public string CurrentBotName { get; set; }
        public ulong PlayerGuid { get; set; }
        // 64-bit GUID formatted as "0xXXXXXXXXXXXXXXXX" for clients without native uint64 JSON support.
        public string PlayerGuidHex { get; set; }
        public string PlayerName { get; set; }
        public string PlayerClass { get; set; }
        public int PlayerLevel { get; set; }
        public uint MapId { get; set; }
        public string ZoneText { get; set; }
        public int TcpPort { get; set; }
        public string PipeName { get; set; }
    }

    public class AuraDto
    {
        public int SpellId { get; set; }
        public string Name { get; set; }
        // 0 = None, 1 = Magic, 2 = Curse, 3 = Disease, 4 = Poison, 9 = Enrage.
        public int DispelType { get; set; }
        public int Mechanic { get; set; }
        public ulong CreatorGuid { get; set; }
        public string CreatorGuidHex { get; set; }
        public int StackCount { get; set; }
        public uint DurationMs { get; set; }
        public uint EndTimeMs { get; set; }
        public int RemainingMs { get; set; }
        public byte Flags { get; set; }
        public bool IsHarmful { get; set; }
        public bool IsActive { get; set; }
        public bool IsPassive { get; set; }
    }

    public class SpellCooldownDto
    {
        public string Name { get; set; }
        public int SpellId { get; set; }
        public int Cost { get; set; }
        // Remaining cooldown (or active GCD) in milliseconds; 0 when ready.
        public int CooldownRemainingMs { get; set; }
    }

    public class ItemSummaryDto
    {
        public ulong Guid { get; set; }
        public string GuidHex { get; set; }
        public int ItemId { get; set; }
        public string Name { get; set; }
        public int StackCount { get; set; }
        // 0 for backpack, 1..4 for extra bags; Slot is 1-based.
        public int Bag { get; set; }
        public int Slot { get; set; }
    }

    public class PetSnapshotDto
    {
        public ulong Guid { get; set; }
        public string GuidHex { get; set; }
        public int EntryId { get; set; }
        public string Name { get; set; }
        public int Health { get; set; }
        public int MaxHealth { get; set; }
        public int Mana { get; set; }
        public int MaxMana { get; set; }
        public ulong TargetGuid { get; set; }
        public string TargetGuidHex { get; set; }
        public PositionDto Position { get; set; }
        public float Facing { get; set; }
    }

    public class LocalPlayerSnapshotDto
    {
        public ulong Guid { get; set; }
        public string GuidHex { get; set; }
        public string Name { get; set; }
        public string Class { get; set; }
        public int Level { get; set; }
        public PositionDto Position { get; set; }
        // Facing yaw in radians [0, 2*PI).
        public float Facing { get; set; }
        public int Health { get; set; }
        public int MaxHealth { get; set; }
        public int Mana { get; set; }
        public int MaxMana { get; set; }
        public int Rage { get; set; }
        public int Energy { get; set; }
        public int RunicPower { get; set; }
        public ulong TargetGuid { get; set; }
        public string TargetGuidHex { get; set; }
        public PositionDto CorpsePosition { get; set; }
        public uint UnitFlags { get; set; }
        public uint DynamicFlags { get; set; }
        public uint MovementFlags { get; set; }
        public bool IsInCombat { get; set; }
        public bool IsMoving { get; set; }
        public bool IsMounted { get; set; }
        public bool IsFalling { get; set; }
        public bool IsSwimming { get; set; }
        public bool IsStunned { get; set; }
        public float BoundingRadius { get; set; }
        public float CombatReach { get; set; }
        public int CastingSpellId { get; set; }
        public string CastingSpellName { get; set; }
        public ulong CastTargetGuid { get; set; }
        public string CastTargetGuidHex { get; set; }
        public uint CastStartTimeMs { get; set; }
        public uint CastEndTimeMs { get; set; }
        public int ChannelingSpellId { get; set; }
        public string ChannelingSpellName { get; set; }
        public uint ChannelStartTimeMs { get; set; }
        public uint ChannelEndTimeMs { get; set; }
        public int FreeBagSlots { get; set; }
        public AuraDto[] Auras { get; set; }
        public SpellCooldownDto[] SpellCooldowns { get; set; }
        public Dictionary<string, int[]> KnownSpells { get; set; }
        public ItemSummaryDto[] InventoryItems { get; set; }
        public PetSnapshotDto Pet { get; set; }
    }

    public class UnitSnapshotDto
    {
        public ulong Guid { get; set; }
        public string GuidHex { get; set; }
        // Creature entry ID (OBJECT_FIELD_ENTRY; 0 for player characters).
        public int EntryId { get; set; }
        public string Name { get; set; }
        public bool IsPlayer { get; set; }
        public bool IsPet { get; set; }
        public ulong SummonedByGuid { get; set; }
        public string SummonedByGuidHex { get; set; }
        public PositionDto Position { get; set; }
        public float Facing { get; set; }
        public float Distance { get; set; }
        public float BoundingRadius { get; set; }
        // Melee hitbox reach in yards (needed for large boss models).
        public float CombatReach { get; set; }
        public bool PlayerIsBehind { get; set; }
        public int Health { get; set; }
        public int MaxHealth { get; set; }
        public int Mana { get; set; }
        public int MaxMana { get; set; }
        public int Rage { get; set; }
        public int Energy { get; set; }
        public int RunicPower { get; set; }
        public int Level { get; set; }
        public ulong TargetGuid { get; set; }
        public string TargetGuidHex { get; set; }
        public string Reaction { get; set; }
        public string CreatureType { get; set; }
        public string CreatureRank { get; set; }
        public int FactionId { get; set; }
        public uint UnitFlags { get; set; }
        public uint DynamicFlags { get; set; }
        public uint MovementFlags { get; set; }
        public bool IsInCombat { get; set; }
        public bool NotAttackable { get; set; }
        public bool TappedByOther { get; set; }
        public bool CanBeLooted { get; set; }
        public bool IsMoving { get; set; }
        public bool IsStunned { get; set; }
        public int CastingSpellId { get; set; }
        public string CastingSpellName { get; set; }
        public ulong CastTargetGuid { get; set; }
        public string CastTargetGuidHex { get; set; }
        public uint CastStartTimeMs { get; set; }
        public uint CastEndTimeMs { get; set; }
        public int ChannelingSpellId { get; set; }
        public string ChannelingSpellName { get; set; }
        public uint ChannelStartTimeMs { get; set; }
        public uint ChannelEndTimeMs { get; set; }
        public AuraDto[] Auras { get; set; }
    }

    // Spell-created ground AoE / void zone (WoWDynamicObject).
    public class DynamicObjectSnapshotDto
    {
        public ulong Guid { get; set; }
        public string GuidHex { get; set; }
        public int EntryId { get; set; }
        public ulong CasterGuid { get; set; }
        public string CasterGuidHex { get; set; }
        public int SpellId { get; set; }
        public string SpellName { get; set; }
        public float Radius { get; set; }
        public PositionDto Position { get; set; }
        public float Distance { get; set; }
    }

    // World prop object (doors, chests, portals, mage tables, soulwells, gathering nodes).
    public class GameObjectSnapshotDto
    {
        public ulong Guid { get; set; }
        public string GuidHex { get; set; }
        public int EntryId { get; set; }
        public string Name { get; set; }
        public PositionDto Position { get; set; }
        public float Distance { get; set; }
    }

    public class SnapshotRequest
    {
        // 0 or negative returns all visible units/objects regardless of distance.
        public float MaxUnitDistance { get; set; } = 0f;
        public float MaxObjectDistance { get; set; } = 0f;
        public bool IncludeUnitAuras { get; set; } = true;
        public bool IncludeSpellCooldowns { get; set; } = true;
        public bool IncludeKnownSpells { get; set; } = false;
        public bool IncludeInventory { get; set; } = false;
        // Optional Lua snippet with "{0}", "{1}", ... placeholders run in the same main-thread frame.
        public string LuaQuery { get; set; }
    }

    public class GameStateSnapshotDto
    {
        public int ProcessId { get; set; }
        public bool IsLoggedIn { get; set; }
        // Client performance counter (ms), on the same clock as CastEndTimeMs and AuraDto.EndTimeMs.
        public uint ServerTimeMs { get; set; }
        public uint MapId { get; set; }
        public string ZoneText { get; set; }
        public string SubZoneText { get; set; }
        public string MinimapZoneText { get; set; }
        public bool IsBotRunning { get; set; }
        public LocalPlayerSnapshotDto Player { get; set; }
        public UnitSnapshotDto[] Units { get; set; }
        public DynamicObjectSnapshotDto[] DynamicObjects { get; set; }
        public GameObjectSnapshotDto[] GameObjects { get; set; }
        public string[] LuaResults { get; set; }
    }

    // Single primitive instruction inside an ExecuteBatch call.
    // Supported Command names: AntiAfk, MoveToward, FacePosition, SetFacing, SetControlBits,
    // StopAllMovement, Jump, Dismount, SetTarget, CastSpellById, CastAtPosition,
    // CastSpellByNameAtPosition, Interact, UseItem, ReleaseCorpse, RetrieveCorpse,
    // ExecuteLua, QueryLua.
    public class RpcCommandDto
    {
        public string Command { get; set; }
        public ulong Guid { get; set; }
        public string GuidHex { get; set; }
        public int SpellId { get; set; }
        public string Name { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        public float Facing { get; set; }
        public int ControlBits { get; set; }
        public bool Enabled { get; set; } = true;
        public string LuaCode { get; set; }
    }

    public class RpcActionResultDto
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
        public string[] Values { get; set; }
    }
}
