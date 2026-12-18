using UnityEngine;

public enum EnemyKind
{
    Gunner,
    Swarmer,
    Brute
}

public static class EnemyCatalog
{
    public static bool HasEncountered(EnemyKind kind) => PlayerPrefs.GetInt(Key(kind)) != 0;

    public static void RecordEncounter(EnemyKind kind)
    {
        if (HasEncountered(kind)) return;

        PlayerPrefs.SetInt(Key(kind), 1);
        PlayerPrefs.Save();
    }

    private static string Key(EnemyKind kind) => "StreetReaper.Enemy." + kind;
}
