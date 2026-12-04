using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Lanza distractores con clic derecho (GDD).
/// Qué se lanza: el lanzable que está en la mano; si no, el primero de la barra rápida;
/// si no, el primero del inventario. Cada ítem trae su proyectil (libro, lata, piedra...).
/// Sin nada de eso: el ítem legado (distractorItem) o freeThrows, con un proyectil al azar.
/// </summary>
public class DistractorThrower : MonoBehaviour
{
    [Header("Throw")]
    [SerializeField] Transform throwOrigin;
    [SerializeField] DistractorProjectile projectilePrefab;
    [Tooltip("Si tiene elementos, cada lanzamiento usa uno al azar (libro, matraz, grapadora...).")]
    [SerializeField] DistractorProjectile[] projectileVariants;
    [SerializeField] float throwForce = 14f;
    [SerializeField] float upwardBias = 0.12f;
    [Tooltip("Giro al soltarlo (rad/s): los objetos no vuelan planos.")]
    [SerializeField] float spin = 6f;

    [Header("Ammo")]
    [SerializeField] ItemDefinition distractorItem;
    [SerializeField] int freeThrows = 5;

    Inventory _inventory;
    QuickBar _quickBar;

    public void SetThrowOrigin(Transform origin)
    {
        throwOrigin = origin;
    }

    public void SetProjectilePrefab(DistractorProjectile prefab)
    {
        projectilePrefab = prefab;
    }

    void Awake()
    {
        _inventory = GetComponent<Inventory>();
        _quickBar = GetComponent<QuickBar>();
        if (throwOrigin == null)
        {
            Camera cam = GetComponentInChildren<Camera>();
            if (cam != null)
                throwOrigin = cam.transform;
        }
    }

    void Update()
    {
        if (Cursor.lockState != CursorLockMode.Locked)
            return;
        GameManager gm = GameManager.Instance;
        if (gm != null && (gm.IsPaused || gm.BlockGameplayInput))
            return;

        Mouse mouse = Mouse.current;
        if (!(mouse != null && mouse.rightButton.wasPressedThisFrame) && !Mando.Lanzar)
            return;

        TryThrow();
    }

    /// <summary>(2026-12-03) Lanza lo que haya, como el clic derecho (lo usa el modo presentación).</summary>
    public void Lanzar() => TryThrow();

    DistractorProjectile ChooseProjectile()
    {
        if (projectileVariants != null && projectileVariants.Length > 0)
        {
            DistractorProjectile v = projectileVariants[Random.Range(0, projectileVariants.Length)];
            if (v != null)
                return v;
        }

        return projectilePrefab;
    }

    /// <summary>El ítem que se va a gastar (null = legado / tiros libres).</summary>
    ItemDefinition ChooseItem()
    {
        if (_quickBar != null)
        {
            ItemDefinition enBarra = _quickBar.PickThrowable();
            if (enBarra != null)
                return enBarra;
        }

        if (_inventory != null)
        {
            foreach (Inventory.Entry e in _inventory.Entries)
            {
                if (e.item != null && e.item.IsThrowable && e.item.Projectile != null && e.count > 0)
                    return e.item;
            }

            if (distractorItem != null && _inventory.HasItem(distractorItem, 1))
                return distractorItem;
        }

        return null;
    }

    void TryThrow()
    {
        ItemDefinition item = ChooseItem();
        DistractorProjectile prefab = item != null && item.Projectile != null ? item.Projectile : ChooseProjectile();
        if (prefab == null || throwOrigin == null)
        {
            Debug.LogWarning("[DistractorThrower] Falta prefab u origen de lanzamiento.", this);
            return;
        }

        if (!TryConsumeAmmo(item))
        {
            GameplayHud hud = FindAnyObjectByType<GameplayHud>();
            if (hud != null)
                hud.ShowFeedback("No tienes nada que lanzar.", 1.6f);
            SonidosJuego.Error();
            Debug.Log("[DistractorThrower] Sin distractores.", this);
            return;
        }

        DistractorProjectile projectile = Instantiate(
            prefab,
            throwOrigin.position + throwOrigin.forward * 0.4f,
            Quaternion.Euler(Random.Range(-25f, 25f), Random.Range(0f, 360f), Random.Range(-25f, 25f)));

        // Sale a 40 cm de la camara y el CharacterController mide 35 de radio: un objeto
        // grande (el teclado) nace tocando al jugador y "chocaria" contra el en su mano.
        IgnorePlayer(projectile);

        Rigidbody rb = projectile.GetComponent<Rigidbody>();
        if (rb != null)
        {
            Vector3 dir = (throwOrigin.forward + Vector3.up * upwardBias).normalized;
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.AddForce(dir * throwForce, ForceMode.VelocityChange);
            rb.angularVelocity = Random.insideUnitSphere * spin;
        }

        Debug.Log($"[DistractorThrower] Lanzado: {(item != null ? item.DisplayName : prefab.name)}.", this);
        Lanzado?.Invoke();
    }

    /// <summary>Se lanzó algo (las manos de primera persona hacen el ademán).</summary>
    public static event System.Action Lanzado;

    void IgnorePlayer(DistractorProjectile projectile)
    {
        Collider[] mine = GetComponentsInChildren<Collider>();
        foreach (Collider p in projectile.GetComponentsInChildren<Collider>())
        {
            foreach (Collider m in mine)
                Physics.IgnoreCollision(p, m);
        }
    }

    bool TryConsumeAmmo(ItemDefinition item)
    {
        if (item != null && _inventory != null && _inventory.ConsumeItem(item, 1))
            return true;

        if (freeThrows > 0)
        {
            freeThrows--;
            return true;
        }

        return false;
    }
}
