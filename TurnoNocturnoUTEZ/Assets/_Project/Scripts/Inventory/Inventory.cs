using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Inventario del jugador: ItemDefinition + cantidad.
/// Lo muestran InventarioUI (Tab) y la barra rápida (QuickBar).
/// </summary>
public class Inventory : MonoBehaviour
{
    public static event Action<ItemDefinition, int> OnItemAdded;

    /// <summary>Cualquier cambio: recoger, gastar, cargar partida.</summary>
    public event Action Changed;

    [Serializable]
    public class Entry
    {
        public ItemDefinition item;
        public int count;

        public Entry(ItemDefinition item, int count)
        {
            this.item = item;
            this.count = count;
        }
    }

    [SerializeField] List<Entry> entries = new List<Entry>();
    [Tooltip("Lugares del inventario (la pantalla muestra 8 x 2).")]
    [SerializeField] int capacity = 16;
    [Tooltip("Lo que el jugador trae al empezar el nivel (si no lo tiene ya).")]
    [SerializeField] List<Entry> startingItems = new List<Entry>();

    public IReadOnlyList<Entry> Entries => entries;
    public int Capacity => capacity;

    void Awake()
    {
        foreach (Entry start in startingItems)
        {
            if (start.item != null && start.count > 0 && CountOf(start.item) == 0)
                Put(start.item, start.count);
        }
    }

    /// <summary>Agrega; false si no cabe nada (pila llena o inventario lleno).</summary>
    public bool AddItem(ItemDefinition item, int amount = 1)
    {
        if (item == null || amount <= 0)
            return false;

        int added = Put(item, amount);
        if (added <= 0)
            return false;

        OnItemAdded?.Invoke(item, added);
        return true;
    }

    /// <summary>Cuánto más cabe de este ítem.</summary>
    public int SpaceFor(ItemDefinition item)
    {
        if (item == null)
            return 0;

        Entry existing = FindEntry(item);
        int max = item.Stackable ? Mathf.Max(1, item.MaxStack) : 1;
        if (existing != null)
            return item.Stackable ? Mathf.Max(0, max - existing.count) : 0;
        return entries.Count < capacity ? max : 0;
    }

    int Put(ItemDefinition item, int amount)
    {
        int room = SpaceFor(item);
        int added = Mathf.Min(room, amount);
        if (added <= 0)
            return 0;

        Entry existing = FindEntry(item);
        if (existing != null)
            existing.count += added;
        else
            entries.Add(new Entry(item, added));

        Changed?.Invoke();
        return added;
    }

    public int CountOf(ItemDefinition item)
    {
        Entry entry = FindEntry(item);
        return entry != null ? entry.count : 0;
    }

    public bool HasItem(ItemDefinition item, int amount = 1)
    {
        Entry entry = FindEntry(item);
        return entry != null && entry.count >= amount;
    }

    public bool HasItemId(string id, int amount = 1)
    {
        foreach (Entry entry in entries)
        {
            if (entry.item != null && entry.item.Id == id && entry.count >= amount)
                return true;
        }

        return false;
    }

    public bool ConsumeItem(ItemDefinition item, int amount = 1)
    {
        Entry entry = FindEntry(item);
        if (entry == null || entry.count < amount)
            return false;

        entry.count -= amount;
        if (entry.count <= 0)
            entries.Remove(entry);
        Changed?.Invoke();
        return true;
    }

    /// <summary>Deja la cantidad exacta (cargar partida / pasar de nivel). 0 lo quita.</summary>
    public void SetCount(ItemDefinition item, int count)
    {
        if (item == null)
            return;

        Entry entry = FindEntry(item);
        int max = item.Stackable ? Mathf.Max(1, item.MaxStack) : 1;
        count = Mathf.Clamp(count, 0, max);
        if (entry == null)
        {
            if (count <= 0 || entries.Count >= capacity)
                return;
            entries.Add(new Entry(item, count));
        }
        else if (count <= 0)
        {
            entries.Remove(entry);
        }
        else
        {
            if (entry.count == count)
                return;
            entry.count = count;
        }

        Changed?.Invoke();
    }

    Entry FindEntry(ItemDefinition item)
    {
        if (item == null)
            return null;

        foreach (Entry entry in entries)
        {
            if (entry.item == item)
                return entry;
        }

        return null;
    }
}
