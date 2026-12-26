using BloogBot.Game.Enums;
using System;

namespace BloogBot.Game.Objects
{
    // A WoW DynamicObject (ObjectType.DynamicObject) is a temporary, spell-created ground effect
    // or persistent AoE zone at a 3D world position (e.g. Blizzard, Rain of Fire, Flamestrike,
    // Consecration, Death and Decay, Flare, or boss void-zone hazards).
    // Unlike a WoWGameObject (doors, chests, herbs, mage tables, soulwells) or an invisible
    // trigger WoWUnit, it has no model interaction or health and is defined by its creating
    // SpellId, CasterGuid, world Position, and ground Radius.
    public class WoWDynamicObject : WoWObject
    {
        internal WoWDynamicObject(
            IntPtr pointer,
            ulong guid,
            ObjectType objectType)
            : base(pointer, guid, objectType)
        {
        }

        // GUID of the unit or player that cast the spell creating this ground effect.
        public ulong CasterGuid
        {
            get
            {
                var descriptorPtr = GetDescriptorPtr();
                if (descriptorPtr == IntPtr.Zero || MemoryAddresses.WoWDynamicObject_CasterOffset == 0)
                {
                    return 0;
                }

                return MemoryManager.ReadUlong(descriptorPtr + MemoryAddresses.WoWDynamicObject_CasterOffset);
            }
        }

        // Spell.dbc ID of the spell that spawned this DynamicObject.
        public int SpellId
        {
            get
            {
                var descriptorPtr = GetDescriptorPtr();
                if (descriptorPtr == IntPtr.Zero || MemoryAddresses.WoWDynamicObject_SpellIdOffset == 0)
                {
                    return 0;
                }

                return MemoryManager.ReadInt(descriptorPtr + MemoryAddresses.WoWDynamicObject_SpellIdOffset);
            }
        }

        // Radius (in yards) of the ground AoE circle around Position.
        public float Radius
        {
            get
            {
                var descriptorPtr = GetDescriptorPtr();
                if (descriptorPtr == IntPtr.Zero || MemoryAddresses.WoWDynamicObject_RadiusOffset == 0)
                {
                    return 0f;
                }

                return MemoryManager.ReadFloat(descriptorPtr + MemoryAddresses.WoWDynamicObject_RadiusOffset);
            }
        }

        public string SpellName
        {
            get
            {
                var spellId = SpellId;
                if (spellId <= 0 || ClientHelper.ClientVersion == ClientVersion.Vanilla)
                {
                    return string.Empty;
                }

                return Functions.GetSpellDBEntry(spellId)?.Name ?? string.Empty;
            }
        }
    }
}
