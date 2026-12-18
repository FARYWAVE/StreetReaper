using UnityEngine;
using System.Collections.Generic;

public sealed class TerminalShop : MonoBehaviour
{
    private const int OfferCount = 3;
    private static readonly List<TerminalShop> ActiveTerminals = new();

    [SerializeField, Min(0.1f)] private float interactionRadius = 2.5f;

    private IReadOnlyList<Perk> _offers;
    private int _offeredWithMask;
    public bool IsUsed { get; private set; }
    public bool CanChoose => isActiveAndEnabled && !IsUsed && !RunEconomy.IsRunEnded && RunPerks.HasUnowned;

    public IReadOnlyList<Perk> GetOffers()
    {
        if (_offers != null && (IsUsed || _offeredWithMask == RunPerks.ActiveMask)) return _offers;

        var available = new List<Perk>();
        var owned = new List<Perk>();
        foreach (Perk perk in RunPerks.All)
            (RunPerks.Has(perk) ? owned : available).Add(perk);

        var offers = new Perk[OfferCount];
        for (int i = 0; i < offers.Length; i++)
        {
            var pool = available.Count > 0 ? available : owned;
            int index = Random.Range(0, pool.Count);
            offers[i] = pool[index];
            pool.RemoveAt(index);
        }

        _offeredWithMask = RunPerks.ActiveMask;
        _offers = System.Array.AsReadOnly(offers);
        return _offers;
    }

    public bool TryChoose(int index)
    {
        if (!CanChoose || _offers == null || index < 0 || index >= _offers.Count) return false;
        if (!RunPerks.TryGrant(_offers[index])) return false;

        IsUsed = true;
        return true;
    }

    public static TerminalShop FindNearby(Vector2 playerPosition)
    {
        TerminalShop nearest = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (var terminal in ActiveTerminals)
        {
            if (!terminal || !terminal.CanChoose) continue;

            float distance = (playerPosition - (Vector2)terminal.transform.position).sqrMagnitude;
            if (distance > terminal.interactionRadius * terminal.interactionRadius || distance >= nearestDistance) continue;

            nearest = terminal;
            nearestDistance = distance;
        }
        return nearest;
    }

    private void OnEnable() => ActiveTerminals.Add(this);

    private void OnDisable() => ActiveTerminals.Remove(this);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRegistry() => ActiveTerminals.Clear();
}
