using System;
using UnityEngine;

public enum Perk { Ricochet, SlideRam, Shatter, SoulHarvest, HeavyCaliber }

public static class RunPerks
{
    private static readonly Perk[] AllPerks = (Perk[])Enum.GetValues(typeof(Perk));
    private static int _active;
    internal static int ActiveMask => _active;
    internal static ReadOnlySpan<Perk> All => AllPerks;
    internal static bool HasUnowned => _active != (1 << AllPerks.Length) - 1;

    public static bool Has(Perk perk) => (uint)perk < AllPerks.Length && (_active & (1 << (int)perk)) != 0;

    internal static bool TryGrant(Perk perk)
    {
        if ((uint)perk >= AllPerks.Length || Has(perk)) return false;

        _active |= 1 << (int)perk;
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset() => _active = 0;
}
