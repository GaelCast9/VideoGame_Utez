using UnityEngine;

/// <summary>
/// Locker / escondite. E para entrar o salir.
/// Si IsSealedFromEnemy: el jugador SÍ puede esconderse; la IA NO lo revisa en Search.
/// </summary>
public class HideSpot : MonoBehaviour, IInteractable
{
    [SerializeField] Transform hidePoint;
    [SerializeField] Transform exitPoint;
    [SerializeField] string promptEnter = "E — Esconderse";
    [SerializeField] string promptExit = "E — Salir del escondite";
    [SerializeField] string promptSealed = "E — Esconderse (sellado)";
    [SerializeField] Collider interactCollider;
    [Tooltip("El jugador puede entrar; el enemigo NO puede abrirlo/buscarlo.")]
    [SerializeField] bool sealedFromEnemy;

    [Header("Modelo")]
    [Tooltip("Casillero normal (el monstruo lo revisa). Si queda vacio se busca el hijo 'Visual_Normal'.")]
    [SerializeField] GameObject visualNormal;
    [Tooltip("Casillero sellado (el monstruo no lo abre). Si queda vacio se busca 'Visual_Sellado'; " +
             "si no existe, el sellado se tine de rojo como antes.")]
    [SerializeField] GameObject visualSellado;

    public Transform HidePoint => hidePoint;
    public Transform ExitPoint => exitPoint;

    /// <summary>Alias legado: sellado para la IA (el jugador sí entra).</summary>
    public bool IsJammed => sealedFromEnemy;
    public bool IsSealedFromEnemy => sealedFromEnemy;
    public Vector3 SearchPosition => hidePoint != null ? hidePoint.position : transform.position;

    /// <summary>Tiene su propio modelo de sellado (no hace falta la esfera roja).</summary>
    public bool HasSealedVisual => visualSellado != null;

    void Awake()
    {
        if (hidePoint == null)
        {
            Transform existing = transform.Find("HidePoint");
            if (existing != null) hidePoint = existing;
        }

        if (exitPoint == null)
        {
            Transform existing = transform.Find("ExitPoint");
            if (existing != null) exitPoint = existing;
        }

        if (interactCollider == null)
            interactCollider = GetComponentInChildren<Collider>();

        if (visualNormal == null)
        {
            Transform t = transform.Find("Visual_Normal");
            if (t != null) visualNormal = t.gameObject;
        }

        if (visualSellado == null)
        {
            Transform t = transform.Find("Visual_Sellado");
            if (t != null) visualSellado = t.gameObject;
        }

        // sin modelo sellado se conserva lo de antes: el tinte solo llega por SetSealedFromEnemy
        if (visualSellado != null)
            ApplySealedVisual();
    }

    public void SetJammed(bool jammed)
    {
        SetSealedFromEnemy(jammed);
    }

    public void SetSealedFromEnemy(bool sealedForEnemy)
    {
        sealedFromEnemy = sealedForEnemy;
        ApplySealedVisual();
    }

    void ApplySealedVisual()
    {
        // Con los dos modelos, el sellado es otro casillero (verde, con candado), no un tinte.
        if (visualSellado != null)
        {
            if (visualNormal != null)
                visualNormal.SetActive(!sealedFromEnemy);
            visualSellado.SetActive(sealedFromEnemy);
            return;
        }

        if (!sealedFromEnemy)
            return;

        Color tint = new Color(0.85f, 0.08f, 0.08f, 1f);
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer rend = renderers[i];
            if (rend == null || rend.sharedMaterial == null)
                continue;

            Material mat = new Material(rend.sharedMaterial);
            if (mat.HasProperty("_BaseColor"))
                mat.SetColor("_BaseColor", tint);
            else
                mat.color = tint;
            rend.material = mat;
        }
    }

    public bool ContainsHiddenPlayer()
    {
        return FindHiddenPlayerHere() != null;
    }

    public string GetPrompt()
    {
        PlayerHideController hiddenPlayer = FindHiddenPlayerHere();
        if (hiddenPlayer != null)
            return promptExit;

        if (sealedFromEnemy)
            return promptSealed;

        return promptEnter;
    }

    public bool CanInteract(GameObject interactor)
    {
        PlayerHideController hide = interactor.GetComponent<PlayerHideController>();
        if (hide == null)
            return false;

        if (hide.IsHidden)
            return hide.CurrentSpot == this;

        return true;
    }

    public void Interact(GameObject interactor)
    {
        PlayerHideController hide = interactor.GetComponent<PlayerHideController>();
        if (hide == null)
        {
            Debug.LogWarning("[HideSpot] El Player no tiene PlayerHideController.", this);
            return;
        }

        if (hide.IsHidden && hide.CurrentSpot == this)
        {
            hide.ExitHide();
            return;
        }

        if (!hide.IsHidden)
        {
            hide.EnterHide(this);
            if (sealedFromEnemy)
                Debug.Log($"[HideSpot] Entró a '{name}' (sellado: la IA no lo abre).", this);
        }
    }

    PlayerHideController FindHiddenPlayerHere()
    {
        PlayerHideController[] players = FindObjectsByType<PlayerHideController>(FindObjectsSortMode.None);
        foreach (PlayerHideController p in players)
        {
            if (p.IsHidden && p.CurrentSpot == this)
                return p;
        }

        return null;
    }
}
