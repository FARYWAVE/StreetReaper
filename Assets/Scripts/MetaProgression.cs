using System;
using UnityEngine;

public enum MetaStat { Health, Damage, Magnet, Slide }

public static class MetaProgression
{
    private const string SoulsKey = "StreetReaper.TotalSouls";
    private const string HealthKey = "StreetReaper.HealthLevel";
    private const string DamageKey = "StreetReaper.DamageLevel";
    private const string MagnetKey = "StreetReaper.MagnetLevel";
    private const string SlideKey = "StreetReaper.SlideMastery";

    public static int TotalSouls => Mathf.Max(0, PlayerPrefs.GetInt(SoulsKey));
    public static int HealthLevel => GetLevel(MetaStat.Health);
    public static int DamageLevel => GetLevel(MetaStat.Damage);
    public static int MagnetLevel => GetLevel(MetaStat.Magnet);
    public static int SlideMastery => GetLevel(MetaStat.Slide);
    public static int TotalLevels => (int)Math.Min(int.MaxValue, (long)HealthLevel + DamageLevel + MagnetLevel + SlideMastery);
    public static float DamageBonus => .25f * DamageLevel;
    public static float MagnetRadius => 6f + MagnetLevel;
    public static float SlideMultiplier => 1f + .05f * SlideMastery;

    public static int GetStartingMaxHealth(int baseHealth = 3)
    {
        return (int)Math.Min(int.MaxValue, (long)baseHealth + HealthLevel);
    }

    private static string Key(MetaStat stat) => stat switch
    {
        MetaStat.Health => HealthKey,
        MetaStat.Damage => DamageKey,
        MetaStat.Magnet => MagnetKey,
        MetaStat.Slide => SlideKey,
        _ => throw new ArgumentOutOfRangeException(nameof(stat))
    };

    public static int GetLevel(MetaStat stat) => Mathf.Max(0, PlayerPrefs.GetInt(Key(stat)));

    public static int GetHealthUpgradeCost() => GetUpgradeCost(MetaStat.Health);
    public static bool TryUpgradeHealth() => TryUpgrade(MetaStat.Health);

    public static int GetUpgradeCost(MetaStat stat)
    {
        float cost = 50f * Mathf.Pow(1.25f, GetLevel(stat));
        return cost >= int.MaxValue ? int.MaxValue : Mathf.RoundToInt(cost);
    }

    public static bool TryUpgrade(MetaStat stat)
    {
        int souls = TotalSouls;
        int cost = GetUpgradeCost(stat);
        int level = GetLevel(stat);
        if (souls < cost || level == int.MaxValue) return false;

        PlayerPrefs.SetInt(SoulsKey, souls - cost);
        PlayerPrefs.SetInt(Key(stat), level + 1);
        PlayerPrefs.Save();
        return true;
    }

    public static void AddSouls(int amount)
    {
        if (amount <= 0) return;

        int souls = TotalSouls;
        PlayerPrefs.SetInt(SoulsKey, souls + Mathf.Min(amount, int.MaxValue - souls));
        PlayerPrefs.Save();
    }
}
