using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class MainMenuController : MonoBehaviour
{
    [SerializeField] private Sprite gunnerPortrait;
    [SerializeField] private Sprite swarmerPortrait;
    [SerializeField] private Sprite brutePortrait;

    private static bool _introPresented;
    private readonly MenuButtonBindings _bindings = new();
    private readonly List<Sprite> _portraits = new();
    private VisualElement _bestiary;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetIntro() => _introPresented = false;

    internal bool TakeIntro()
    {
        if (_introPresented) return false;
        _introPresented = true;
        return true;
    }

    internal void Bind(VisualElement root, Action play, Action altar, Action bestiary, Action back)
    {
        Unbind();
        _bestiary = root.Q<ScrollView>("BestiaryList");
        BindButton(root, "PlayButton", play);
        BindButton(root, "MainAltarButton", altar);
        BindButton(root, "MainBestiaryButton", bestiary);
        BindButton(root, "BestiaryBackButton", back);
        BindButton(root, "ExitButton", Application.Quit);
    }

    private void BindButton(VisualElement root, string name, Action action)
    {
        _bindings.Add(root.Q<Button>(name), action);
    }

    private void OnDisable() => Unbind();

    internal void Unbind()
    {
        _bindings.Clear();
        ClearBestiary();
        _bestiary = null;
    }

    private void ClearBestiary()
    {
        _bestiary?.Clear();
        foreach (Sprite portrait in _portraits) Destroy(portrait);
        _portraits.Clear();
    }

    internal void RefreshBestiary()
    {
        if (_bestiary == null) return;
        ClearBestiary();
        AddEnemy(EnemyKind.Gunner, gunnerPortrait, "СТРЕЛОК", "3 HP / ВЫСТРЕЛ", "Используйте укрытие или сблизьтесь для удара.");
        AddEnemy(EnemyKind.Swarmer, swarmerPortrait, "БЕГУН", "3 HP / РЫВОК", "Перепрыгните рывок и атакуйте сзади.");
        AddEnemy(EnemyKind.Brute, brutePortrait, "ГРОМИЛА", "8 HP / ТЯЖЁЛЫЙ ВЫСТРЕЛ", "Держите дистанцию и меняйте высоту.");
    }

    private void AddEnemy(EnemyKind kind, Sprite source, string title, string stats, string tip)
    {
        bool encountered = EnemyCatalog.HasEncountered(kind);
        var row = new VisualElement();
        row.AddToClassList("enemy-entry");
        row.EnableInClassList("is-locked", !encountered);
        var portrait = new Image { scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
        portrait.AddToClassList("enemy-portrait");
        if (encountered && source != null)
        {
            Rect sourceRect = source.rect;
            float side = Mathf.Min(sourceRect.width, sourceRect.height) * .46f;
            var crop = new Rect(sourceRect.center.x - side * .5f, sourceRect.y + sourceRect.height * .52f, side, side);
            portrait.sprite = Sprite.Create(source.texture, crop, Vector2.one * .5f, source.pixelsPerUnit);
            _portraits.Add(portrait.sprite);
        }
        row.Add(portrait);

        var copy = new VisualElement();
        copy.AddToClassList("enemy-copy");
        AddLabel(copy, encountered ? title : "???", "enemy-name");
        AddLabel(copy, encountered ? stats : "ЕЩЁ НЕ ВСТРЕЧЕН", "enemy-stats");
        if (encountered) AddLabel(copy, tip, "enemy-tip");
        row.Add(copy);
        _bestiary.Add(row);
    }

    private static void AddLabel(VisualElement parent, string text, string className)
    {
        var label = new Label(text);
        label.AddToClassList(className);
        parent.Add(label);
    }
}

internal sealed class MenuButtonBindings
{
    private static float _lastHover = float.NegativeInfinity;
    private readonly List<(Button Button, Action Click)> _items = new();

    internal void Add(Button button, Action action)
    {
        if (button == null) return;
        Action click = () =>
        {
            GameAudio.Play("ui_click", Vector3.zero, false, .43f);
            action();
        };
        button.clicked += click;
        button.RegisterCallback<PointerEnterEvent>(OnHover);
        _items.Add((button, click));
    }

    internal void Clear()
    {
        foreach (var item in _items)
        {
            item.Button.clicked -= item.Click;
            item.Button.UnregisterCallback<PointerEnterEvent>(OnHover);
        }
        _items.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset() => _lastHover = float.NegativeInfinity;

    private static void OnHover(PointerEnterEvent evt)
    {
        if (evt.currentTarget is not Button button || !button.enabledInHierarchy || Time.unscaledTime - _lastHover < .07f) return;
        _lastHover = Time.unscaledTime;
        GameAudio.Play("ui_hover", Vector3.zero, false, .29f);
    }
}
