using System;

namespace BloogBot.Game.Enums
{
    [Flags]
    public enum AuraFlags : byte
    {
        None = 0x00,
        EffIndex0 = 0x01,
        EffIndex1 = 0x02,
        EffIndex2 = 0x04,
        NotCaster = 0x08,
        Positive = 0x10,
        Duration = 0x20,
        Negative = 0x80,
        Harmful = Negative
    }
}
