using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Marcado de objetos estáticos (2026-09-17).
///
/// Trampa que nos costó las sondas de reflejo: `GameObjectUtility.SetStaticEditorFlags` marca
/// SOLO el objeto que le pasas, no a sus hijos (en el Inspector, Unity pregunta "¿también los
/// hijos?"; por código no pregunta nada). Como los prefabs del kit del pasillo guardan la malla
/// en un hijo (`FloorTile_00_00/SM_FloorTile`), el renderer quedaba sin `ReflectionProbeStatic`
/// y el horneado de reflejos veía la escena vacía: cubemaps negros.
///
/// Por eso las herramientas de montaje llaman a `Marcar` (recursivo) y no a la de Unity.
/// </summary>
public static class Dev_Estaticos
{
    /// <summary>Como SetStaticEditorFlags pero bajando a todos los hijos.</summary>
    public static void Marcar(GameObject go, StaticEditorFlags flags)
    {
        if (go == null) return;

        GameObjectUtility.SetStaticEditorFlags(go, flags);
        foreach (Transform h in go.transform)
            Marcar(h.gameObject, flags);
    }

    /// <summary>
    /// Arregla escenas ya montadas: a cada renderer sin flags le copia los del primer padre que
    /// sí los tenga. No toca nada que ya tenga flags propios (las mallas juntadas, por ejemplo,
    /// van a propósito sin ContributeGI) ni nada suelto que deba moverse.
    /// </summary>
    public static int Propagar(Scene esc)
    {
        int n = 0;
        foreach (GameObject raiz in esc.GetRootGameObjects())
        {
            foreach (Renderer r in raiz.GetComponentsInChildren<Renderer>(true))
            {
                if (GameObjectUtility.GetStaticEditorFlags(r.gameObject) != 0)
                    continue;

                StaticEditorFlags heredados = 0;
                for (Transform p = r.transform.parent; p != null; p = p.parent)
                {
                    heredados = GameObjectUtility.GetStaticEditorFlags(p.gameObject);
                    if (heredados != 0) break;
                }
                if (heredados == 0)
                    continue;

                GameObjectUtility.SetStaticEditorFlags(r.gameObject, heredados);
                n++;
            }
        }

        if (n > 0)
            EditorSceneManager.MarkSceneDirty(esc);
        return n;
    }

    [MenuItem("Tools/TurnoNocturno/Reflejos/0 - Propagar flags estáticos a los hijos")]
    public static void PropagarEscenaAbierta()
    {
        Scene esc = SceneManager.GetActiveScene();
        Debug.Log($"[Estaticos] {esc.name}: {Propagar(esc)} renderers heredaron los flags de su padre.");
    }
}
