using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

[DefaultExecutionOrder(-100)]
[RequireComponent(typeof(UIDocument))]
public class UIController : MonoBehaviour
{
    private enum Page { Run, Main, Death, Altar, Bestiary, Terminal, Pause }

    [SerializeField] private HealthComponent playerHealth;
    [SerializeField] private Sprite portraitSource;
    private Sprite _portrait;
    private readonly VisualElement[] _healthPips = new VisualElement[20];
    private readonly VisualElement[] _slidePips = new VisualElement[3];
    private readonly MenuButtonBindings _bindings = new();
    private readonly List<(MetaStat Stat, Label Level, VisualElement[] Pips, Button Buy)> _upgrades = new();
    private readonly Button[] _perkChoices = new Button[3];
    private VisualElement _hudRoot;
    private VisualElement _deathScreen, _runHud, _controls, _damageFlash, _weaponPanel;
    private VisualElement _mainScreen, _altarScreen, _bestiaryScreen, _perkScreen, _pauseScreen, _startPrompt;
    private Label _healthLabel, _timerLabel, _comboLabel, _killsLabel, _deathStats;
    private Label _runSoulsLabel, _soulsLabel, _totalSoulsLabel, _terminalPrompt;
    private Label _weaponName;
    private HealthComponent _observedHealth;
    private PlayerController _movement;
    private ProjectileWeapon _weapon;
    private WeaponManager _weaponManager;
    private int _shownSlot;
    private MainMenuController _mainMenu;
    private TerminalShop _openTerminal;
    private Page _page, _altarReturn;
    private float _hitUntil;
    private int _lastHealth;
    private int _shownSouls = -1;
    private bool _dead;
    private bool _pageInitialized, _ownsPause;

    private void OnEnable()
    {
        BindHud();
        BindPlayerHealth();
        if (_observedHealth != null && (_observedHealth.Health > 0 || _observedHealth.IsDead))
            RefreshPlayerHealth();
    }

    private void BindHud()
    {
        if (_hudRoot != null) return;
        var root = GetComponent<UIDocument>().rootVisualElement;
        if (root == null || root.childCount == 0) return;
        _hudRoot = root;
        _deathScreen = root.Q("DeathScreen");
        _runHud = root.Q("RunHud");
        _controls = root.Q("RestartHintContainer");
        _startPrompt = root.Q("StartPrompt");
        _mainScreen = root.Q("MainMenu");
        _altarScreen = root.Q("AltarScreen");
        _bestiaryScreen = root.Q("BestiaryScreen");
        _perkScreen = root.Q("PerkScreen");
        _pauseScreen = root.Q("PauseScreen");
        _damageFlash = root.Q("DamageFlash");
        _weaponPanel = root.Q("WeaponPanel");
        _weaponName = root.Q<Label>("WeaponName");
        _healthLabel = root.Q<Label>("HealthLabel");
        _timerLabel = root.Q<Label>("TimerLabel");
        _comboLabel = root.Q<Label>("ComboLabel");
        _killsLabel = root.Q<Label>("KillsLabel");
        _deathStats = root.Q<Label>("DeathStats");
        _runSoulsLabel = root.Q<Label>("RunSoulsLabel");
        _soulsLabel = root.Q<Label>("SoulsLabel");
        _totalSoulsLabel = root.Q<Label>("TotalSoulsLabel");
        _terminalPrompt = root.Q<Label>("TerminalPrompt");
        var segments = root.Q("HealthSegments");
        if (segments != null)
        {
            segments.Clear();
            for (int i = 0; i < _healthPips.Length; i++)
            {
                var pip = new VisualElement { pickingMode = PickingMode.Ignore };
                pip.AddToClassList("health-pip");
                segments.Add(pip);
                _healthPips[i] = pip;
            }
        }
        for (int i = 0; i < _slidePips.Length; i++) _slidePips[i] = root.Q("SlidePip" + i);
        BindButton(root.Q<Button>("RestartButton"), OnRestart);
        BindButton(root.Q<Button>("QuickRestartButton"), OnRestart);
        BindButton(root.Q<Button>("ResumeButton"), ResumeRun);
        BindButton(root.Q<Button>("PauseRestartButton"), OnRestart);
        BindButton(root.Q<Button>("DeathAltarButton"), OpenAltar);
        BindButton(root.Q<Button>("DeathMenuButton"), () => SetPage(Page.Main));
        BindButton(root.Q<Button>("AltarBackButton"), CloseAltar);
        BindButton(root.Q<Button>("BestiaryButton"), OpenBestiary);
        BindButton(root.Q<Button>("MainMenuButton"), () => SetPage(Page.Main));
        for (int i = 0; i < _perkChoices.Length; i++)
        {
            int index = i;
            _perkChoices[i] = root.Q<Button>("PerkChoice" + i);
            BindButton(_perkChoices[i], () => ChoosePerk(index));
        }

        BuildAltar(root.Q<ScrollView>("UpgradeList"));
        if (!TryGetComponent(out _mainMenu)) _mainMenu = gameObject.AddComponent<MainMenuController>();
        _mainMenu.Bind(root, OnPlay, OpenAltar, OpenBestiary, () => SetPage(Page.Main));
        if (!_pageInitialized)
        {
            _pageInitialized = true;
            _page = _mainScreen != null && _mainMenu.TakeIntro() && !(GameManager.Instance?.HasStarted ?? false) ? Page.Main : Page.Run;
        }
        SetPage(_page);
        if (_page == Page.Altar) RefreshAltar();
        if (_page == Page.Bestiary) _mainMenu.RefreshBestiary();
        _shownSlot = 0;
        RefreshWeapon();
        _shownSouls = -1;
        UpdateRunSouls();
        var portraitView = root.Q<Image>("Portrait");
        if (portraitView != null && portraitSource != null)
        {
            Rect source = portraitSource.rect;
            _portrait = Sprite.Create(portraitSource.texture, new Rect(source.x + 80, source.y + 100, 96, 96), new Vector2(0.5f, 0.5f), 96);
            portraitView.sprite = _portrait;
            portraitView.scaleMode = ScaleMode.ScaleToFit;
        }
    }

    private void BindButton(Button button, Action action)
    {
        _bindings.Add(button, action);
    }

    private void Start()
    {
        BindHud();
        BindPlayerHealth();
        RefreshPlayerHealth();
    }

    private void BindPlayerHealth()
    {
        if (_observedHealth != null) return;
        if (playerHealth == null)
        {
            var player = GameObject.FindGameObjectWithTag("Player");
            if (player != null) playerHealth = player.GetComponent<HealthComponent>();
        }
        if (playerHealth == null) return;

        _observedHealth = playerHealth;
        _movement = playerHealth.GetComponent<PlayerController>();
        _weapon = playerHealth.GetComponent<ProjectileWeapon>();
        _weaponManager = playerHealth.GetComponent<WeaponManager>();
        RefreshWeapon();
        _lastHealth = playerHealth.MaxHealth;
        _observedHealth.OnHealthChanged += UpdateHealth;
        _observedHealth.OnDeath += ShowDeathScreen;
    }

    private void RefreshPlayerHealth()
    {
        if (_observedHealth == null) return;
        UpdateHealth(_observedHealth.Health, _observedHealth.MaxHealth);
        if (_observedHealth.IsDead) ShowDeathScreen();
    }

    private void OnDisable()
    {
        ReleasePause();
        GameManager.Instance?.SetStartInputBlocked(false);
        if (_page == Page.Terminal) _page = Page.Run;
        _openTerminal = null;
        _terminalPrompt?.AddToClassList("is-hidden");
        if (_portrait != null) { Destroy(_portrait); _portrait = null; }
        _bindings.Clear();
        _upgrades.Clear();
        if (_mainMenu != null) _mainMenu.Unbind();
        _hudRoot = null;
        if (_observedHealth != null)
        {
            _observedHealth.OnHealthChanged -= UpdateHealth;
            _observedHealth.OnDeath -= ShowDeathScreen;
        }
        _observedHealth = null;
    }

    private void Update()
    {
        if (_page == Page.Main) _mainScreen?.EnableInClassList("is-drifting", (int)(Time.unscaledTime / 7f) % 2 != 0);
        _damageFlash?.EnableInClassList("is-hit", Time.unscaledTime < _hitUntil);
        if (Input.GetKeyDown(KeyCode.Escape)) HandleEscape();
        else if (Input.GetKeyDown(KeyCode.I))
        {
            if (_page == Page.Altar) CloseAltar();
            else if (_page == Page.Run || _page == Page.Death) OpenAltar();
        }
        if (_page == Page.Terminal)
        {
            if (!_openTerminal || !_openTerminal.isActiveAndEnabled) SetPage(Page.Run);
            return;
        }
        if (_page != Page.Run) return;

        bool waiting = GameManager.Instance != null && !GameManager.Instance.HasStarted;
        _startPrompt?.EnableInClassList("is-hidden", !waiting);
        TerminalShop nearby = !waiting && _observedHealth != null ? TerminalShop.FindNearby(_observedHealth.transform.position) : null;
        _terminalPrompt?.EnableInClassList("is-hidden", !nearby);
        if (nearby && Input.GetKeyDown(KeyCode.E)) OpenTerminal(nearby);
        if (_timerLabel != null) _timerLabel.text = RunTime();
        if (_comboLabel != null) _comboLabel.text = CombatStats.Combo.ToString();
        if (_killsLabel != null) _killsLabel.text = CombatStats.Kills.ToString();
        UpdateRunSouls();
        if (_movement != null)
            for (int i = 0; i < _slidePips.Length; i++)
                _slidePips[i]?.EnableInClassList("is-empty", _movement.SlideRemaining01 < (i + 1) / 3f);
        RefreshWeapon();
    }

    private void HandleEscape()
    {
        if (_page == Page.Altar) CloseAltar();
        else if (_page == Page.Bestiary) SetPage(Page.Main);
        else if (_page == Page.Pause) ResumeRun();
        else if (_page == Page.Run && !_dead && _pauseScreen != null) SetPage(Page.Pause);
    }

    private void ResumeRun()
    {
        if (_page == Page.Pause) SetPage(Page.Run);
    }

    private void RefreshWeapon()
    {
        int slot = _weaponManager != null ? _weaponManager.ActiveSlot : 1;
        if (_shownSlot != slot)
        {
            _shownSlot = slot;
            _weaponPanel?.EnableInClassList("is-melee", slot == 2);
            if (_weaponName != null) _weaponName.text = slot == 2 ? "2 / КЛИНОК" : "1 / ПИСТОЛЕТ";
        }
        bool ready = _weaponManager != null ? _weaponManager.CanAttack : _weapon != null && _weapon.CanShoot;
        _weaponPanel?.EnableInClassList("is-cooling", !ready);
    }

    private void UpdateHealth(int current, int maximum)
    {
        if (current < _lastHealth) _hitUntil = Time.unscaledTime + 0.16f;
        _lastHealth = current;
        if (_healthLabel != null) _healthLabel.text = current + " / " + maximum;
        int filled = Mathf.CeilToInt(_healthPips.Length * (current / (float)Mathf.Max(1, maximum)));
        for (int i = 0; i < _healthPips.Length; i++) _healthPips[i]?.EnableInClassList("is-empty", i >= filled);
    }

    private static string RunTime()
    {
        int seconds = Mathf.FloorToInt(GameManager.Instance?.RunElapsedSeconds ?? Time.timeSinceLevelLoad);
        return (seconds / 60).ToString("00") + ":" + (seconds % 60).ToString("00");
    }

    private void ShowDeathScreen()
    {
        int souls = RunEconomy.BankRun();
        _dead = true;
        _openTerminal = null;
        SetPage(Page.Death);
        if (_deathStats != null) _deathStats.text = RunTime() + "  /  УБИЙСТВА " + CombatStats.Kills;
        if (_soulsLabel != null) _soulsLabel.text = "+" + souls + " ДУШ";
    }

    private void SetPage(Page page)
    {
        _page = page;
        bool modal = page == Page.Altar || page == Page.Terminal || page == Page.Pause;
        if (modal && !_ownsPause && !_dead && Time.timeScale > 0f)
        {
            _ownsPause = true;
            Time.timeScale = 0f;
        }
        else if (!modal) ReleasePause();

        GameManager.Instance?.SetStartInputBlocked(page != Page.Run);
        SetVisible(_runHud, page == Page.Run);
        SetVisible(_controls, page == Page.Run);
        SetVisible(_startPrompt, page == Page.Run && !(GameManager.Instance?.HasStarted ?? true));
        SetVisible(_terminalPrompt, false);
        SetVisible(_deathScreen, page == Page.Death);
        SetVisible(_mainScreen, page == Page.Main);
        SetVisible(_altarScreen, page == Page.Altar);
        SetVisible(_bestiaryScreen, page == Page.Bestiary);
        SetVisible(_perkScreen, page == Page.Terminal);
        SetVisible(_pauseScreen, page == Page.Pause);
        if (page != Page.Terminal) _openTerminal = null;
    }

    private void ReleasePause()
    {
        if (!_ownsPause) return;
        _ownsPause = false;
        if (!_dead && !(GameManager.Instance?.IsPlayerDead ?? false) && Time.timeScale == 0f) Time.timeScale = 1f;
    }

    private static void SetVisible(VisualElement view, bool visible) => view?.EnableInClassList("is-hidden", !visible);

    private void OnPlay()
    {
        if (_dead)
        {
            OnRestart();
            return;
        }

        SetPage(Page.Run);
        GameManager.Instance?.TryStartRun();
    }

    private void OpenAltar()
    {
        if (_altarScreen == null || _page == Page.Altar || _page == Page.Terminal) return;
        _altarReturn = _page;
        RefreshAltar();
        SetPage(Page.Altar);
    }

    private void CloseAltar() => SetPage(_altarReturn);

    private void OpenBestiary()
    {
        if (_bestiaryScreen == null) return;
        _mainMenu.RefreshBestiary();
        SetPage(Page.Bestiary);
    }

    private void OpenTerminal(TerminalShop terminal)
    {
        if (_perkScreen == null || !terminal.CanChoose || Time.timeScale <= 0f) return;
        IReadOnlyList<Perk> offers = terminal.GetOffers();
        for (int i = 0; i < _perkChoices.Length; i++)
        {
            Button button = _perkChoices[i];
            if (button == null) continue;
            SetVisible(button, i < offers.Count);
            if (i >= offers.Count) continue;
            button.text = PerkText(offers[i]);
            button.SetEnabled(!RunPerks.Has(offers[i]));
        }
        _openTerminal = terminal;
        SetPage(Page.Terminal);
    }

    private void ChoosePerk(int index)
    {
        if (_page == Page.Terminal && _openTerminal && _openTerminal.TryChoose(index)) SetPage(Page.Run);
    }

    private static string PerkText(Perk perk) => perk switch
    {
        Perk.Ricochet => "СВИНЦОВЫЙ РИКОШЕТ\n1 отскок пули от земли",
        Perk.SlideRam => "ТАРАННЫЙ ПОДКАТ\n2 урона и отбрасывание",
        Perk.Shatter => "ОСКОЛОЧНАЯ ДЕТОНАЦИЯ\n3 осколка при гибели врага",
        Perk.SoulHarvest => "ЖАТВА ДУШ\n+50% радиуса сбора / +1 душа за ближний бой",
        Perk.HeavyCaliber => "ТЯЖЁЛЫЙ КАЛИБР\n+1 урона / −10% скорострельности",
        _ => string.Empty
    };

    private void BuildAltar(ScrollView list)
    {
        if (list == null) return;
        list.Clear();
        AddUpgrade(list, MetaStat.Health, "health-icon", "ЗДОРОВЬЕ", "+1 HP");
        AddUpgrade(list, MetaStat.Damage, "damage-icon", "УРОН", "+0,25");
        AddUpgrade(list, MetaStat.Magnet, "magnet-icon", "МАГНЕТИЗМ", "+1 м");
        AddUpgrade(list, MetaStat.Slide, "slide-icon", "ПОДКАТ", "+5%");
    }

    private void AddUpgrade(VisualElement list, MetaStat stat, string icon, string name, string gain)
    {
        var row = new VisualElement();
        row.AddToClassList("upgrade-row");
        var mark = new VisualElement { pickingMode = PickingMode.Ignore };
        mark.AddToClassList("upgrade-icon");
        mark.AddToClassList(icon);
        row.Add(mark);
        var details = new VisualElement { pickingMode = PickingMode.Ignore };
        details.AddToClassList("upgrade-details");
        var title = new Label(name);
        title.AddToClassList("upgrade-name");
        details.Add(title);
        var bonus = new Label(gain);
        bonus.AddToClassList("upgrade-bonus");
        details.Add(bonus);
        row.Add(details);
        var progress = new VisualElement { pickingMode = PickingMode.Ignore };
        progress.AddToClassList("upgrade-progress");
        var level = new Label();
        level.AddToClassList("upgrade-level");
        progress.Add(level);
        var track = new VisualElement();
        track.AddToClassList("upgrade-track");
        var pips = new VisualElement[5];
        for (int i = 0; i < pips.Length; i++)
        {
            pips[i] = new VisualElement();
            pips[i].AddToClassList("upgrade-pip");
            track.Add(pips[i]);
        }
        progress.Add(track);
        row.Add(progress);
        var buy = new Button();
        buy.AddToClassList("menu-button");
        buy.AddToClassList("upgrade-buy");
        buy.tooltip = "Купить уровень";
        BindButton(buy, () =>
        {
            if (_page != Page.Altar) return;
            MetaProgression.TryUpgrade(stat);
            RefreshAltar();
        });
        row.Add(buy);
        list.Add(row);
        _upgrades.Add((stat, level, pips, buy));
    }

    private void UpdateRunSouls()
    {
        int souls = RunEconomy.SoulsCollectedInRun;
        if (_runSoulsLabel == null || _shownSouls == souls) return;
        _runSoulsLabel.text = "ДУШИ  " + souls;
        _shownSouls = souls;
    }

    private void RefreshAltar()
    {
        int totalSouls = MetaProgression.TotalSouls;
        if (_totalSoulsLabel != null) _totalSoulsLabel.text = "ДУШИ  " + totalSouls;
        foreach (var upgrade in _upgrades)
        {
            int level = MetaProgression.GetLevel(upgrade.Stat);
            int cost = MetaProgression.GetUpgradeCost(upgrade.Stat);
            upgrade.Level.text = "УР. " + level;
            for (int i = 0; i < upgrade.Pips.Length; i++)
                upgrade.Pips[i].EnableInClassList("is-filled", i < level);
            upgrade.Buy.text = "+  " + cost;
            upgrade.Buy.SetEnabled(level < int.MaxValue && totalSouls >= cost);
        }
    }

    private void OnRestart()
    {
        if (GameManager.Instance != null) GameManager.Instance.RestartLevel();
    }
}
