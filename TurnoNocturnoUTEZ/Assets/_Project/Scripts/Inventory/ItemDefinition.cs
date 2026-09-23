using UnityEngine;

public enum ItemType
{
    Key,
    Keycard,
    Battery,
    Fuse,
    Distractor,
    Flashlight
}

/// <summary>
/// Dato de un ítem (ScriptableObject). No es un objeto de escena:
/// es una "ficha" reutilizable (nombre, tipo, cuánta batería recarga, etc.).
/// </summary>
[CreateAssetMenu(fileName = "Item_", menuName = "Turno Nocturno/Item Definition", order = 0)]
public class ItemDefinition : ScriptableObject
{
    [SerializeField] string id = "item";
    [SerializeField] string displayName = "Ítem";
    [SerializeField] ItemType itemType = ItemType.Key;
    [SerializeField] [TextArea] string description;
    [SerializeField] float batteryRestore = 0f;
    [SerializeField] bool stackable = true;
    [SerializeField] int maxStack = 99;

    [Header("Inventario y mano")]
    [Tooltip("Icono del inventario y de la barra rápida.")]
    [SerializeField] Texture2D icon;
    [Tooltip("Modelo que se ve en la mano al elegirlo en la barra rápida (opcional).")]
    [SerializeField] GameObject handModel;
    [Tooltip("Pose del modelo en la mano, relativa a la cámara.")]
    [SerializeField] Vector3 handPosition = new Vector3(0.15f, -0.17f, 0.30f);
    [SerializeField] Vector3 handEuler = new Vector3(15f, -25f, 0f);
    [SerializeField] float handScale = 1f;

    [Header("Lanzable")]
    [Tooltip("Lo que sale volando con clic derecho (solo los de tipo Distractor).")]
    [SerializeField] DistractorProjectile projectile;

    public string Id => id;
    public string DisplayName => displayName;
    public ItemType ItemType => itemType;
    public string Description => description;
    public float BatteryRestore => batteryRestore;
    public bool Stackable => stackable;
    public int MaxStack => maxStack;

    public Texture2D Icon => icon;
    public GameObject HandModel => handModel;
    public Vector3 HandPosition => handPosition;
    public Vector3 HandEuler => handEuler;
    public float HandScale => handScale;
    public DistractorProjectile Projectile => projectile;

    public bool IsThrowable => itemType == ItemType.Distractor;

    /// <summary>Lo que entra solo a la barra rápida al recogerlo (las baterías no).</summary>
    public bool GoesToQuickBar => itemType != ItemType.Battery;

    /// <summary>Etiqueta corta para el inventario.</summary>
    public string CategoryLabel
    {
        get
        {
            switch (itemType)
            {
                case ItemType.Flashlight: return "Herramienta";
                case ItemType.Battery: return "Consumible";
                case ItemType.Key:
                case ItemType.Keycard: return "Llave";
                case ItemType.Fuse: return "Pieza clave";
                case ItemType.Distractor: return "Lanzable · hace ruido al caer";
                default: return string.Empty;
            }
        }
    }
}
