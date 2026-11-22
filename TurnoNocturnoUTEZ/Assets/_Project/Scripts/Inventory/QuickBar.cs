using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

/// <summary>
/// Barra de acceso rápido de 4 lugares: el 1 es la mano vacía y los otros 3 llevan
/// objetos del inventario. Teclas 1-4 o rueda del mouse. Lo elegido se ve en la mano.
///
/// - Linterna: F la prende/apaga (si no está en la mano, F la saca). Al guardarla se apaga.
/// - Lanzable: clic derecho lo lanza. Sin nada lanzable en la mano, se lanza el primero de
///   la barra (se lanza con la otra mano: la linterna no se guarda).
/// - Batería: clic izquierdo recarga la linterna.
/// Lo nuevo que se recoge entra solo al primer lugar libre.
/// </summary>
[RequireComponent(typeof(Inventory))]
public class QuickBar : MonoBehaviour
{
    public const int ItemSlots = 3;

    /// <summary>Cambió lo que hay en la barra o lo elegido.</summary>
    public event Action Changed;

    [Tooltip("Donde cuelgan los modelos en la mano (la cámara si se deja vacío).")]
    [SerializeField] Transform handAnchor;
    [Tooltip("Al empezar, sacar la linterna si la trae.")]
    [SerializeField] bool startWithFlashlight = true;

    readonly ItemDefinition[] _slots = new ItemDefinition[ItemSlots];
    readonly HashSet<ItemDefinition> _placedOnce = new HashSet<ItemDefinition>();
    readonly Dictionary<ItemDefinition, GameObject> _views = new Dictionary<ItemDefinition, GameObject>();

    Inventory _inventory;
    FlashlightController _flashlight;
    PlayerHideController _hide;
    GameObject _shownView;
    int _selected;
    float _changedAt = -10f;

    /// <summary>0 = mano; 1..3 = lugares de objetos.</summary>
    public int Selected => _selected;
    public ItemDefinition Held => _selected == 0 ? null : _slots[_selected - 1];
    public float LastChangeTime => _changedAt;
    public Inventory Inventory => _inventory;

    public ItemDefinition GetSlot(int index) => index >= 0 && index < ItemSlots ? _slots[index] : null;

    void Awake()
    {
        _inventory = GetComponent<Inventory>();
        _flashlight = GetComponent<FlashlightController>();
        _hide = GetComponent<PlayerHideController>();
        if (handAnchor == null)
        {
            Camera cam = GetComponentInChildren<Camera>(true);
            handAnchor = cam != null ? cam.transform : transform;
        }
    }

    void OnEnable()
    {
        _inventory.Changed += OnInventoryChanged;
    }

    void OnDisable()
    {
        _inventory.Changed -= OnInventoryChanged;
    }

    void Start()
    {
        OnInventoryChanged();
        int linterna = IndexOfType(ItemType.Flashlight);
        Select(startWithFlashlight && linterna >= 0 ? linterna + 1 : 0, force: true);
        _changedAt = -10f;   // al empezar no se anuncia nada
    }

    void Update()
    {
        if (!CanUseInput())
            return;

        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) Select(0);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) Select(1);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) Select(2);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) Select(3);
        }

        // control: LB / RB recorren la barra como la rueda
        if (Mando.Siguiente) Cycle(1);
        else if (Mando.Anterior) Cycle(-1);

        Mouse mouse = Mouse.current;
        if (mouse == null)
            return;

        float wheel = mouse.scroll.ReadValue().y;
        if (wheel > 0.01f) Cycle(-1);
        else if (wheel < -0.01f) Cycle(1);

        if (Cursor.lockState == CursorLockMode.Locked && mouse.leftButton.wasPressedThisFrame)
            UseHeld();
    }

    void LateUpdate()
    {
        // escondido en un casillero no se ve nada en la mano
        if (_shownView != null)
        {
            bool visible = _hide == null || !_hide.IsHidden;
            if (_shownView.activeSelf != visible)
                _shownView.SetActive(visible);
        }
    }

    bool CanUseInput()
    {
        if (InventarioUI.IsOpen)
            return false;
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsPaused || gm.BlockGameplayInput))
            return false;
        if (Time.timeScale <= 0.01f)
            return false;
        return _hide == null || !_hide.IsHidden;
    }

    // ------------------------------------------------------------------ elegir

    public void Select(int index, bool force = false)
    {
        index = Mathf.Clamp(index, 0, ItemSlots);
        if (index > 0 && _slots[index - 1] == null)
            return;
        if (index == _selected && !force)
            return;

        _selected = index;
        _changedAt = Time.unscaledTime;
        ApplyHeld();
        Changed?.Invoke();
    }

    void Cycle(int step)
    {
        for (int k = 1; k <= ItemSlots + 1; k++)
        {
            int i = ((_selected + step * k) % (ItemSlots + 1) + ItemSlots + 1) % (ItemSlots + 1);
            if (i == 0 || _slots[i - 1] != null)
            {
                Select(i);
                return;
            }
        }
    }

    /// <summary>Saca un objeto a la mano (lo mete a la barra si no estaba).</summary>
    public bool Equip(ItemDefinition item)
    {
        if (item == null || _inventory.CountOf(item) <= 0)
            return false;

        int i = Array.IndexOf(_slots, item);
        if (i < 0)
        {
            i = Array.IndexOf(_slots, null);
            if (i < 0)
                i = _selected > 0 ? _selected - 1 : 0;
            _slots[i] = item;
            _placedOnce.Add(item);
        }

        Select(i + 1, force: true);
        return true;
    }

    public bool EquipFlashlight()
    {
        foreach (Inventory.Entry e in _inventory.Entries)
        {
            if (e.item != null && e.item.ItemType == ItemType.Flashlight && e.count > 0)
                return Equip(e.item);
        }

        return false;
    }

    public bool HasFlashlightItem()
    {
        foreach (Inventory.Entry e in _inventory.Entries)
        {
            if (e.item != null && e.item.ItemType == ItemType.Flashlight && e.count > 0)
                return true;
        }

        return false;
    }

    // ---------------------------------------------------------------- asignar

    /// <summary>Pone un objeto en el lugar 0..2 (si ya estaba en otro, se intercambian).</summary>
    public void Assign(int slot, ItemDefinition item)
    {
        if (slot < 0 || slot >= ItemSlots)
            return;
        if (item != null && _inventory.CountOf(item) <= 0)
            return;

        int previo = item != null ? Array.IndexOf(_slots, item) : -1;
        if (previo == slot)
            return;
        if (previo >= 0)
            _slots[previo] = _slots[slot];
        _slots[slot] = item;
        if (item != null)
            _placedOnce.Add(item);

        if (_selected > 0 && _slots[_selected - 1] == null)
            _selected = 0;
        _changedAt = Time.unscaledTime;
        ApplyHeld();
        Changed?.Invoke();
    }

    public void Clear(int slot) => Assign(slot, null);

    int IndexOfType(ItemType type)
    {
        for (int i = 0; i < ItemSlots; i++)
        {
            if (_slots[i] != null && _slots[i].ItemType == type)
                return i;
        }

        return -1;
    }

    void OnInventoryChanged()
    {
        bool seleccionPerdida = false;
        for (int i = 0; i < ItemSlots; i++)
        {
            if (_slots[i] == null || _inventory.CountOf(_slots[i]) > 0)
                continue;
            _placedOnce.Remove(_slots[i]);
            _slots[i] = null;
            if (_selected == i + 1)
                seleccionPerdida = true;
        }

        foreach (Inventory.Entry e in _inventory.Entries)
        {
            if (e.item == null || e.count <= 0 || !e.item.GoesToQuickBar)
                continue;
            if (Array.IndexOf(_slots, e.item) >= 0 || _placedOnce.Contains(e.item))
                continue;
            int libre = Array.IndexOf(_slots, null);
            if (libre < 0)
                break;
            _slots[libre] = e.item;
            _placedOnce.Add(e.item);
        }

        // lo que ya no esta en el inventario tampoco cuenta como "ya puesto"
        _placedOnce.RemoveWhere(it => it == null || _inventory.CountOf(it) <= 0);

        if (seleccionPerdida)
            _selected = 0;
        ApplyHeld();
        Changed?.Invoke();
    }

    // ---------------------------------------------------------------- usar

    /// <summary>Lo que se lanza con clic derecho: lo de la mano o el primer lanzable de la barra.</summary>
    public ItemDefinition PickThrowable()
    {
        ItemDefinition held = Held;
        if (held != null && held.IsThrowable && _inventory.CountOf(held) > 0)
            return held;

        foreach (ItemDefinition s in _slots)
        {
            if (s != null && s.IsThrowable && _inventory.CountOf(s) > 0)
                return s;
        }

        return null;
    }

    void UseHeld()
    {
        ItemDefinition held = Held;
        if (held == null)
            return;

        switch (held.ItemType)
        {
            case ItemType.Flashlight:
                if (_flashlight != null)
                    _flashlight.Toggle();
                break;
            case ItemType.Battery:
                UseBattery(held);
                break;
        }
    }

    /// <summary>Recarga la linterna con una batería del inventario.</summary>
    public bool UseBattery(ItemDefinition battery)
    {
        if (battery == null || battery.ItemType != ItemType.Battery || _flashlight == null)
            return false;
        if (_flashlight.CurrentBattery >= _flashlight.MaxBattery - 0.5f)
        {
            Feedback("La linterna ya está cargada.");
            SonidosJuego.Error();
            return false;
        }
        if (!_inventory.ConsumeItem(battery, 1))
            return false;

        _flashlight.AddBattery(battery.BatteryRestore > 0f ? battery.BatteryRestore : 25f);
        Feedback("Linterna recargada.");
        return true;
    }

    static void Feedback(string msg)
    {
        GameplayHud hud = FindAnyObjectByType<GameplayHud>();
        if (hud != null)
            hud.ShowFeedback(msg, 1.8f);
    }

    // ------------------------------------------------------------- en la mano

    void ApplyHeld()
    {
        ItemDefinition held = Held;
        bool linterna = held != null && held.ItemType == ItemType.Flashlight;
        if (_flashlight != null)
            _flashlight.SetEquipped(linterna);

        // la linterna trae su propio modelo (FlashlightController)
        ShowView(linterna ? null : held);
    }

    void ShowView(ItemDefinition item)
    {
        if (_shownView != null)
            _shownView.SetActive(false);
        _shownView = null;

        if (item == null || item.HandModel == null || handAnchor == null)
            return;

        if (!_views.TryGetValue(item, out GameObject view) || view == null)
        {
            view = Instantiate(item.HandModel, handAnchor, false);
            view.name = "EnMano_" + item.Id;
            view.transform.localPosition = item.HandPosition;
            view.transform.localRotation = Quaternion.Euler(item.HandEuler);
            view.transform.localScale = Vector3.one * Mathf.Max(0.01f, item.HandScale);
            foreach (Renderer r in view.GetComponentsInChildren<Renderer>(true))
            {
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            }
            foreach (Collider c in view.GetComponentsInChildren<Collider>(true))
                Destroy(c);
            _views[item] = view;
        }

        view.SetActive(_hide == null || !_hide.IsHidden);
        _shownView = view;
    }
}
