using UnityEngine;

public static class RunEconomy
{
    private static bool _banked;

    public static int SoulsCollectedInRun { get; private set; }
    public static bool IsRunEnded => _banked;

    public static void AddSouls(int amount)
    {
        if (_banked || amount <= 0) return;

        SoulsCollectedInRun += Mathf.Min(amount, int.MaxValue - SoulsCollectedInRun);
    }

    public static int BankRun()
    {
        if (!_banked)
        {
            MetaProgression.AddSouls(SoulsCollectedInRun);
            _banked = true;
        }

        return SoulsCollectedInRun;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ResetRun()
    {
        SoulsCollectedInRun = 0;
        _banked = false;
        RunPerks.Reset();
    }
}
