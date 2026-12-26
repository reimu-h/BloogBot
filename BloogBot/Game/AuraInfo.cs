namespace BloogBot.Game
{
    // Active buff or debuff metadata on a WoWUnit. In WotLK (3.3.5a), read from the 24-byte
    // client AuraRec struct and paired with cached Spell.dbc fields.
    public class AuraInfo
    {
        public AuraInfo(
            int spellId,
            string name,
            int dispelType,
            int mechanic,
            ulong creatorGuid,
            int stackCount,
            uint durationMs,
            uint endTimeMs,
            int remainingMs,
            byte flags,
            bool isHarmful,
            bool isActive,
            bool isPassive)
        {
            SpellId = spellId;
            Name = name ?? string.Empty;
            DispelType = dispelType;
            Mechanic = mechanic;
            CreatorGuid = creatorGuid;
            StackCount = stackCount;
            DurationMs = durationMs;
            EndTimeMs = endTimeMs;
            RemainingMs = remainingMs;
            Flags = flags;
            IsHarmful = isHarmful;
            IsActive = isActive;
            IsPassive = isPassive;
        }

        public int SpellId { get; }
        public string Name { get; }
        // SpellDispelType.dbc ID: 0 = None, 1 = Magic, 2 = Curse, 3 = Disease, 4 = Poison, 9 = Enrage.
        public int DispelType { get; }
        public int Mechanic { get; }
        // GUID of the unit that applied this aura (distinguishes own DoTs/HoTs from other casters).
        public ulong CreatorGuid { get; }
        public int StackCount { get; }
        public uint DurationMs { get; }
        // Client performance-counter timestamp (ms) when the aura expires (0 if permanent).
        public uint EndTimeMs { get; }
        public int RemainingMs { get; }
        public byte Flags { get; }
        public bool IsHarmful { get; }
        public bool IsActive { get; }
        public bool IsPassive { get; }
    }
}
