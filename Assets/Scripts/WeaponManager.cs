using System;
using UnityEngine;

[DisallowMultipleComponent]
[DefaultExecutionOrder(20)]
public sealed class WeaponManager : MonoBehaviour
{
    public const int RangedSlot = 1;
    public const int MeleeSlot = 2;

    [SerializeField] private PlayerCombat ranged;
    [SerializeField] private MeleeWeapon melee;
    [SerializeField] private WeaponAim aim;

    private HealthComponent _health;

    public int ActiveSlot { get; private set; } = RangedSlot;
    public bool CanAttack => ActiveSlot == MeleeSlot ? melee != null && melee.CanSwing : ranged != null && ranged.CanShoot;
    public event Action<int> OnSlotChanged;

    private void Awake()
    {
        _health = GetComponent<HealthComponent>();
        if (ranged == null) ranged = GetComponent<PlayerCombat>();
        if (melee == null) melee = GetComponent<MeleeWeapon>();
        if (aim == null) aim = GetComponent<WeaponAim>();
    }

    private void OnEnable() => UpdateWeaponView();

    private void Update()
    {
        if (Time.timeScale <= 0f || (_health != null && _health.IsDead) ||
            (GameManager.Instance != null && !GameManager.Instance.HasStarted)) return;

        if (Input.GetKeyDown(KeyCode.Alpha1)) SelectSlot(RangedSlot);
        else if (Input.GetKeyDown(KeyCode.Alpha2)) SelectSlot(MeleeSlot);
        else if (!Mathf.Approximately(Input.mouseScrollDelta.y, 0f)) SelectSlot(ActiveSlot == RangedSlot ? MeleeSlot : RangedSlot);

        if (MeleeWeapon.QuickAttackPressed()) melee?.TrySwing();
        else if (Input.GetMouseButtonDown(0))
        {
            if (ActiveSlot == MeleeSlot) melee?.TrySwing();
            else ranged?.TryShoot();
        }
    }

    public void SelectSlot(int slot)
    {
        if ((slot != RangedSlot && slot != MeleeSlot) || slot == ActiveSlot || (_health != null && _health.IsDead)) return;

        ActiveSlot = slot;
        UpdateWeaponView();
        OnSlotChanged?.Invoke(slot);
    }

    private void UpdateWeaponView()
    {
        if (aim != null) aim.SetRangedVisible(ActiveSlot == RangedSlot);
    }
}
