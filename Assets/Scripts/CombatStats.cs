using UnityEngine;

public static class CombatStats
{
    public static int Kills { get; private set; }
    private static int _combo;
    private static float _lastKill = -100;
    public static int Combo => Time.time - _lastKill <= 3f ? _combo : 0;

    public static void Reset()
    {
        Kills = 0;
        _combo = 0;
        _lastKill = -100;
    }

    public static void RegisterKill()
    {
        _combo = Combo + 1;
        _lastKill = Time.time;
        Kills++;
    }
}
