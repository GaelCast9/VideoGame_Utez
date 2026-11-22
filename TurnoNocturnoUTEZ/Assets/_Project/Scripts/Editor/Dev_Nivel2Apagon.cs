#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Nivel 2 — Apagón (2026-11-21). Decisión del usuario: el nivel 2 deja de ser el bloque gris y
/// pasa a ser el MISMO edificio del nivel 1, pero con la luz ida (ver <see cref="Apagon"/>):
///   · empiezas donde acabó el nivel 1, en la salida lateral (EXIT), que ya no abre,
///   · el fusible está tirado en la bodega del ala de Soporte y Sistemas (la que no tenía juego),
///   · la salida es el acceso principal del vestíbulo (de ahí, al nivel 3: el exterior),
///   · el monstruo en dificultad Media,
///   · la llave ya la traes del nivel 1 (RunProgress), así que aquí no está.
/// El nivel 1 ya no trae el fusible tirado en el pasillo: si se recogía allí, este nivel quedaba
/// resuelto antes de empezar.
///
/// Level_02 se regenera COPIANDO Level_01 (conserva su GUID: la lista del build y el paso desde
/// el nivel 1 siguen apuntando bien). Así, lo que se mejore en Level_01 llega al nivel 2 volviendo
/// a correr este menú.
/// </summary>
public static class Dev_Nivel2Apagon
{
    const string Level01 = "Assets/_Project/Scenes/Level_01.unity";
    const string Level02 = "Assets/_Project/Scenes/Level_02.unity";

    // dónde van las cosas (Unity)
    static readonly Vector3 Inicio = new(0f, 0.12f, -14.5f);             // junto al EXIT de abajo, mirando al vestíbulo
    static readonly Vector3 Monstruo = new(-2.0f, 0.07f, 21.5f);         // en el vestíbulo
    static readonly Vector3 Fusible = new(-1.8f, 0.04f, 38.5f);          // bodega del ala de Soporte, entre estantes y cubetas
    static readonly Vector3 Salida = new(8.9f, 1.2f, 21.8f);             // dentro del acceso principal (x = 9.9)

    static readonly Vector3[] Emergencias =
    {
        // pasillo de abajo y de arriba (x = 0, bajo el plafón)
        new(0f, 2.6f, 14f), new(0f, 2.6f, 5f), new(0f, 2.6f, -4f), new(0f, 2.6f, -13f),
        new(0f, 6.1f, 14f), new(0f, 6.1f, 5f), new(0f, 6.1f, -4f), new(0f, 6.1f, -13f),
        // vestíbulo (planta baja, junto al acceso, y descanso de arriba)
        new(-3f, 2.6f, 21.5f), new(6f, 2.6f, 21.5f), new(-5f, 6.1f, 20f),
        // ala de Soporte: entrada, centro de cómputo y bodega
        new(0f, 2.6f, 27.5f), new(6f, 2.6f, 28.5f), new(-1.5f, 2.6f, 38f),
    };

    [MenuItem("Tools/TurnoNocturno/Nivel 2/1 - Crear Nivel 2 Apagón (desde Level_01)")]
    public static void Crear()
    {
        if (Application.isPlaying) { Debug.LogError("[N2] Sal de Play Mode primero."); return; }
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) { Debug.LogError("[N2] Guarda las escenas abiertas primero."); return; }

        var log = new List<string>();

        // 1. el nivel 1 ya no trae el fusible
        Scene l1 = EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);
        GameObject fusibleL1 = Buscar(l1, "Pickup_Fuse");
        if (fusibleL1 != null && fusibleL1.activeSelf)
        {
            fusibleL1.SetActive(false);
            EditorSceneManager.MarkSceneDirty(l1);
            EditorSceneManager.SaveScene(l1);
            log.Add("nivel 1: fusible del pasillo apagado");
        }

        // 2. copia del archivo (el .meta de Level_02 se queda: mismo GUID)
        File.Copy(Level01, Level02, true);
        AssetDatabase.ImportAsset(Level02, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        Scene s = EditorSceneManager.OpenScene(Level02, OpenSceneMode.Single);

        // 3. arranque, textos y dificultad
        var boot = Object.FindAnyObjectByType<LevelBootstrap>(FindObjectsInactive.Include);
        if (boot != null)
        {
            var so = new SerializedObject(boot);
            so.FindProperty("levelId").stringValue = "Level_02";
            SerializedProperty dif = so.FindProperty("startDifficulty");
            dif.enumValueIndex = System.Array.IndexOf(dif.enumNames, "Medium");
            so.FindProperty("clearRunProgressOnThisLevel").boolValue = false;   // la llave viene del nivel 1
            so.ApplyModifiedPropertiesWithoutUndo();
            log.Add("arranque: Level_02, dificultad Media, conserva lo del nivel 1");
        }
        var hud = Object.FindAnyObjectByType<LevelObjectiveHud>(FindObjectsInactive.Include);
        if (hud != null)
        {
            var so = new SerializedObject(hud);
            so.FindProperty("levelTitle").stringValue = "Nivel 2 — Apagón";
            string[] t =
            {
                "1. Se fue la luz: busca el fusible en la bodega del ala de Soporte",
                "2. Cuida la batería: solo quedan las luces de emergencia",
                "3. Sal por el acceso principal del vestíbulo: afuera sigue el nivel 3",
            };
            SerializedProperty lineas = so.FindProperty("lines");
            lineas.arraySize = t.Length;
            for (int i = 0; i < t.Length; i++) lineas.GetArrayElementAtIndex(i).stringValue = t[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // 4. la salida: del EXIT lateral al acceso principal, y pide el fusible
        var fin = Object.FindAnyObjectByType<LevelCompleteTrigger>(FindObjectsInactive.Include);
        if (fin != null)
        {
            fin.gameObject.name = "LevelComplete_L02";
            fin.transform.SetPositionAndRotation(Salida, Quaternion.identity);
            var box = fin.GetComponent<BoxCollider>();
            if (box != null) { box.isTrigger = true; box.center = Vector3.zero; box.size = new Vector3(1.2f, 2.4f, 3.2f); }
            var so = new SerializedObject(fin);
            so.FindProperty("requiredItemId").stringValue = "fuse_industrial";
            so.FindProperty("nextSceneName").stringValue = "Level_03";
            so.FindProperty("blockedMessage").stringValue = "Te falta el fusible: está en la bodega del ala de Soporte.";
            so.FindProperty("completeTitle").stringValue = "NIVEL 2 COMPLETO";
            so.ApplyModifiedPropertiesWithoutUndo();
            log.Add($"salida en el acceso principal {Salida}");
        }

        // 5. objetos: sin llave (ya la traes), el fusible en la bodega
        GameObject llave = Buscar(s, "Pickup_Key_Aula");
        if (llave != null) { Object.DestroyImmediate(llave); log.Add("llave quitada (viene del nivel 1)"); }
        GameObject fusible = Buscar(s, "Pickup_Fuse");
        if (fusible != null)
        {
            fusible.SetActive(true);
            fusible.transform.position = Fusible;
            log.Add($"fusible en la bodega {Fusible}");
        }

        // 6. jugador y monstruo
        GameObject jugador = Buscar(s, "Player");
        if (jugador != null) jugador.transform.SetPositionAndRotation(Inicio, Quaternion.identity);
        GameObject monstruo = Buscar(s, "Enemy_Espectro");
        if (monstruo != null) monstruo.transform.position = Monstruo;

        // 7. el apagón
        foreach (GameObject viejo in s.GetRootGameObjects().Where(g => g.name == "Apagon").ToList())
            Object.DestroyImmediate(viejo);
        var raiz = new GameObject("Apagon");
        SceneManager.MoveGameObjectToScene(raiz, s);
        var apagon = raiz.AddComponent<Apagon>();
        var sa = new SerializedObject(apagon);
        SerializedProperty lista = sa.FindProperty("emergencias");
        lista.arraySize = Emergencias.Length;
        for (int i = 0; i < Emergencias.Length; i++) lista.GetArrayElementAtIndex(i).vector3Value = Emergencias[i];
        sa.ApplyModifiedPropertiesWithoutUndo();
        log.Add($"apagón: {Emergencias.Length} luces de emergencia");

        EditorSceneManager.MarkSceneDirty(s);
        EditorSceneManager.SaveScene(s);
        Debug.Log("[N2] Nivel 2 — Apagón listo:\n  " + string.Join("\n  ", log));
    }

    static GameObject Buscar(Scene s, string nombre)
    {
        foreach (GameObject r in s.GetRootGameObjects())
        {
            if (r.name == nombre) return r;
            foreach (Transform t in r.GetComponentsInChildren<Transform>(true))
                if (t.name == nombre) return t.gameObject;
        }
        return null;
    }
}
#endif
