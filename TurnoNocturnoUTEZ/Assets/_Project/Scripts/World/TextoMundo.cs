using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// (2026-11-28) Los letreros 3D (TextMesh) se veían a través de las paredes: el material de fuente
/// de Unity no prueba la profundidad en URP. Al cargar cada escena (también las salas aditivas), a
/// cada TextMesh se le pone un material con <c>Resources/Shaders/TextoMundo</c>: la misma textura
/// de su fuente, pero tapado por lo que tenga delante. Un material por fuente, compartido.
/// </summary>
public static class TextoMundo
{
    static readonly Dictionary<Font, Material> s_materiales = new();
    static Shader s_sombreador;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        s_materiales.Clear();
        s_sombreador = null;
        SceneManager.sceneLoaded -= AlCargar;
        Font.textureRebuilt -= AlReconstruir;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Iniciar()
    {
        SceneManager.sceneLoaded += AlCargar;
        Font.textureRebuilt += AlReconstruir;
    }

    static void AlCargar(Scene escena, LoadSceneMode modo)
    {
        foreach (GameObject raiz in escena.GetRootGameObjects())
            foreach (TextMesh t in raiz.GetComponentsInChildren<TextMesh>(true))
                Aplicar(t);
    }

    /// <summary>Le pone al letrero el material que respeta la profundidad (se puede llamar varias veces).</summary>
    public static void Aplicar(TextMesh t)
    {
        if (t == null || t.font == null) return;
        Material m = MaterialDe(t.font);
        MeshRenderer r = t.GetComponent<MeshRenderer>();
        if (m != null && r != null) r.sharedMaterial = m;
    }

    static Material MaterialDe(Font fuente)
    {
        if (s_materiales.TryGetValue(fuente, out Material m) && m != null) return m;
        if (s_sombreador == null) s_sombreador = Resources.Load<Shader>("Shaders/TextoMundo");
        if (s_sombreador == null || !s_sombreador.isSupported || fuente.material == null) return null;
        m = new Material(s_sombreador) { name = "TextoMundo " + fuente.name, hideFlags = HideFlags.HideAndDontSave };
        m.mainTexture = fuente.material.mainTexture;
        s_materiales[fuente] = m;
        return m;
    }

    // la textura de una fuente dinámica crece cuando pide letras nuevas
    static void AlReconstruir(Font fuente)
    {
        if (fuente != null && s_materiales.TryGetValue(fuente, out Material m) && m != null && fuente.material != null)
            m.mainTexture = fuente.material.mainTexture;
    }
}
