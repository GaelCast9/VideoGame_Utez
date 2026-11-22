#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// Planta alta: el juego (2026-11-21). Decisión del usuario: la planta alta es parte del nivel 1 y
/// la LLAVE está arriba, en el laboratorio de la planta alta. Hay que subir, y el monstruo te
/// puede seguir por la escalera. El nivel 2 no cambia.
///
/// Todo lo de juego vive en Level_01, como lo de abajo. Las salas son escenas que se cargan y
/// descargan, y lo que viviera en ellas reaparecería al volver a cargarlas. Este menú:
///   · sube la llave al laboratorio de arriba (el mismo sitio, 3.50 m más arriba),
///   · crea "PlantaAlta_Gameplay" (FUERA de Pasillo_Gameplay, para que 'Pasillo UTEZ' y 'Props
///     UTEZ' no los bajen al pasillo de abajo) con su zona de casilleros (5, uno sellado, como
///     abajo), una batería y dos lanzables,
///   · agrega puntos de patrulla en el pasillo de arriba (el monstruo recorre los dos pisos),
///   · cambia los textos del objetivo,
///   · vuelve a hornear el NavMesh con el vestíbulo y la planta alta abiertos, y comprueba que
///     hay camino de la planta baja a la alta.
/// Se puede volver a correr: rehace lo suyo y no toca lo de abajo.
/// </summary>
public static class Dev_PlantaAltaJuego
{
    const string Level01 = "Assets/_Project/Scenes/Level_01.unity";
    const string RutaVestibulo = "Assets/_Project/Scenes/Vestibulo.unity";
    const string RutaP2 = "Assets/_Project/Scenes/Pasillo_P2.unity";
    const string RutaLocker = "Assets/_Project/Prefabs/Interactables/Locker_HideSpot.prefab";
    const string Raiz = "PlantaAlta_Gameplay";
    const float Arriba = Dev_SetupPlantaAlta.Entrepiso;     // 3.50

    /// <summary>Lo que se repite arriba, en el mismo sitio que abajo (esos sitios ya esquivan
    /// bancas, extintores, pilares y casilleros, y el kit de arriba es el mismo).</summary>
    static readonly string[] PickupsArriba = { "Pickup_Battery", "Pickup_Lata", "Pickup_Piedra" };

    /// <summary>Patrulla de arriba (Unity x, z). Se recorre después de la de abajo: del EXIT de abajo
    /// el monstruo vuelve al vestíbulo, sube, recorre el pasillo de arriba y baja.</summary>
    static readonly Vector2[] PatrullaArriba =
    {
        new(-0.6f, 13.76f), new(0.6f, 4.0f), new(-0.6f, -6.0f), new(0.6f, -15.24f),
    };

    [MenuItem("Tools/TurnoNocturno/Planta alta/1 - Juego de la planta alta (Level_01)")]
    public static void Armar()
    {
        if (Application.isPlaying) { Debug.LogError("[PA] Sal de Play Mode primero."); return; }
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty)
            {
                Debug.LogError("[PA] Hay escenas sin guardar: guárdalas y vuelve a correr el menú.");
                return;
            }

        Scene s = SceneManager.GetActiveScene();
        if (s.path != Level01) s = EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);

        var log = new List<string>();

        // 1. la llave, al laboratorio de arriba
        GameObject llave = Buscar(s, "Pickup_Key_Aula");
        if (llave != null)
        {
            Vector3 p = llave.transform.position;
            if (p.y < 2f) p.y += Arriba;     // solo si sigue abajo (se puede volver a correr)
            llave.transform.position = p;
            log.Add($"llave en {p:F2} (Lab_Computo_P2)");
        }
        else log.Add("NO encontré Pickup_Key_Aula");

        // 2. la raíz de lo de arriba, desde cero
        foreach (GameObject vieja in s.GetRootGameObjects().Where(g => g.name == Raiz).ToList())
            UnityEngine.Object.DestroyImmediate(vieja);
        var raiz = new GameObject(Raiz);
        SceneManager.MoveGameObjectToScene(raiz, s);

        log.Add(Casilleros(s, raiz.transform));
        log.Add(Pickups(s, raiz.transform));
        log.Add(Patrulla(s));
        log.Add(Textos(s));

        // 3. el NavMesh (los casilleros nuevos son colliders macizos: va después)
        EditorSceneManager.MarkSceneDirty(s);
        Dev_SetupPasilloLevel01.HornearNavMesh();
        log.Add(ComprobarCamino());

        EditorSceneManager.SaveScene(s);
        Debug.Log("[PA] Planta alta lista:\n  " + string.Join("\n  ", log));
    }

    // ------------------------------------------------------------------ casilleros

    static string Casilleros(Scene s, Transform raiz)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaLocker);
        if (prefab == null) return $"NO encontré {RutaLocker}";

        // los de abajo (zona activa del pasillo): se repiten arriba en el mismo sitio y con el
        // mismo giro (mirando al centro del pasillo)
        GameObject zonaAbajo = Buscar(s, "Building_Lab");
        if (zonaAbajo == null) return "NO encontré Building_Lab (los casilleros de abajo)";
        HideSpot[] abajo = zonaAbajo.GetComponentsInChildren<HideSpot>(true);

        var zona = new GameObject("Building_PlantaAlta");
        zona.transform.SetParent(raiz, false);
        var hz = zona.AddComponent<BuildingHideZone>();

        var nuevos = new List<HideSpot>();
        for (int i = 0; i < abajo.Length; i++)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, zona.transform);
            go.name = $"Locker_P2_{i + 1:00}";
            go.transform.SetPositionAndRotation(abajo[i].transform.position + Vector3.up * Arriba,
                                                abajo[i].transform.rotation);
            var hs = go.GetComponent<HideSpot>();
            if (hs != null) nuevos.Add(hs);
        }

        var so = new SerializedObject(hz);
        so.FindProperty("buildingId").stringValue = "PlantaAlta";
        SerializedProperty lista = so.FindProperty("lockers");
        lista.arraySize = nuevos.Count;
        for (int i = 0; i < nuevos.Count; i++)
            lista.GetArrayElementAtIndex(i).objectReferenceValue = nuevos[i];
        so.ApplyModifiedPropertiesWithoutUndo();
        return $"{nuevos.Count} casilleros arriba (zona 'PlantaAlta': el director sella 1)";
    }

    // ------------------------------------------------------------------ objetos

    static string Pickups(Scene s, Transform raiz)
    {
        var hechos = new List<string>();
        foreach (string nombre in PickupsArriba)
        {
            GameObject src = Buscar(s, nombre);
            if (src == null) { hechos.Add($"(no está {nombre})"); continue; }
            // copia de la escena con su visual y su trigger ya ajustados
            GameObject go = UnityEngine.Object.Instantiate(src, raiz);
            go.name = nombre + "_P2";
            go.transform.SetPositionAndRotation(src.transform.position + Vector3.up * Arriba, src.transform.rotation);
            hechos.Add(go.name);
        }
        return "objetos arriba: " + string.Join(", ", hechos);
    }

    // ------------------------------------------------------------------ patrulla

    static string Patrulla(Scene s)
    {
        GameObject wps = Buscar(s, "EnemyWaypoints");
        if (wps == null) return "NO encontré EnemyWaypoints";

        foreach (Transform t in wps.transform.Cast<Transform>().Where(t => t.name.StartsWith("WP_P2_")).ToList())
            UnityEngine.Object.DestroyImmediate(t.gameObject);
        for (int i = 0; i < PatrullaArriba.Length; i++)
        {
            var g = new GameObject($"WP_P2_{i}");
            g.transform.SetParent(wps.transform, false);
            g.transform.position = new Vector3(PatrullaArriba[i].x, Arriba, PatrullaArriba[i].y);
        }

        EnemyBrain brain = UnityEngine.Object.FindAnyObjectByType<EnemyBrain>(FindObjectsInactive.Include);
        if (brain == null) return "NO encontré el EnemyBrain";
        var so = new SerializedObject(brain);
        SerializedProperty lista = so.FindProperty("waypoints");
        lista.arraySize = wps.transform.childCount;
        for (int i = 0; i < wps.transform.childCount; i++)
            lista.GetArrayElementAtIndex(i).objectReferenceValue = wps.transform.GetChild(i);
        so.ApplyModifiedPropertiesWithoutUndo();
        return $"patrulla: {wps.transform.childCount} puntos ({PatrullaArriba.Length} arriba)";
    }

    // ------------------------------------------------------------------ textos

    static string Textos(Scene s)
    {
        int n = 0;
        var hud = UnityEngine.Object.FindAnyObjectByType<LevelObjectiveHud>(FindObjectsInactive.Include);
        if (hud != null)
        {
            var so = new SerializedObject(hud);
            so.FindProperty("levelTitle").stringValue = "Nivel 1 — Docencia 4";
            SerializedProperty lineas = so.FindProperty("lines");
            string[] t =
            {
                "1. Sube a la planta alta",
                "2. Consigue la llave en el laboratorio de arriba",
                "3. Baja y sal por el EXIT del pasillo: ahí empieza el nivel 2",
            };
            lineas.arraySize = t.Length;
            for (int i = 0; i < t.Length; i++) lineas.GetArrayElementAtIndex(i).stringValue = t[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            n++;
        }

        var fin = UnityEngine.Object.FindAnyObjectByType<LevelCompleteTrigger>(FindObjectsInactive.Include);
        if (fin != null)
        {
            var so = new SerializedObject(fin);
            SerializedProperty msg = so.FindProperty("blockedMessage");
            if (msg != null)
            {
                msg.stringValue = "Consigue la llave en el laboratorio de arriba.";
                so.ApplyModifiedPropertiesWithoutUndo();
                n++;
            }
        }
        return $"textos del objetivo: {n} componentes";
    }

    // ------------------------------------------------------------------ NavMesh

    /// <summary>
    /// Corre <paramref name="accion"/> (el horneado) con el vestíbulo y la planta alta abiertos.
    /// Durante el horneado apaga dos cosas que lo estropean, y luego las deja como estaban:
    ///   · Tope_Cercano (Level_01): la pared invisible de la boca del pasillo. Con ella, el pasillo
    ///     queda cortado del vestíbulo.
    ///   · el techo de la planta alta: es una caja, y saldría NavMesh flotando sobre ella.
    /// Las escenas que abrió las cierra sin guardar. El NavMesh vive en Level_01 y sirve aunque
    /// la planta alta esté descargada: el monstruo camina sobre él, no sobre los colliders.
    /// </summary>
    /// <summary>Las salas de los dos pisos (2026-11-21: el monstruo entra a las salas, así que
    /// también van en el NavMesh). Aula_103 no: no tiene puerta.</summary>
    static readonly string[] Salas =
    {
        "Assets/_Project/Scenes/Aula_101.unity", "Assets/_Project/Scenes/Aula_102.unity",
        "Assets/_Project/Scenes/Lab_Computo.unity", "Assets/_Project/Scenes/Bano_Mujeres.unity",
        "Assets/_Project/Scenes/Ala_Soporte.unity",
        "Assets/_Project/Scenes/Aula_201.unity", "Assets/_Project/Scenes/Aula_202.unity",
        "Assets/_Project/Scenes/Lab_Computo_P2.unity", "Assets/_Project/Scenes/Bano_Mujeres_P2.unity",
    };

    public static void ConPlantaAltaAbierta(Action accion)
    {
        Scene activa = SceneManager.GetActiveScene();
        var abiertas = new List<Scene>();
        foreach (string ruta in new[] { RutaVestibulo, RutaP2 }.Concat(Salas))
        {
            if (!File.Exists(ruta)) continue;
            Scene ya = SceneManager.GetSceneByPath(ruta);
            if (ya.IsValid() && ya.isLoaded) continue;
            abiertas.Add(EditorSceneManager.OpenScene(ruta, OpenSceneMode.Additive));
        }
        if (activa.IsValid()) SceneManager.SetActiveScene(activa);

        var apagados = new List<GameObject>();
        GameObject tope = GameObject.Find("Tope_Cercano");
        if (tope != null) apagados.Add(tope);
        // las hojas de las puertas de sala (cerradas tapan el hueco): el monstruo las abre al llegar
        GameObject puertas = GameObject.Find("Puertas");
        if (puertas != null) apagados.Add(puertas);
        Scene p2 = SceneManager.GetSceneByPath(RutaP2);
        if (p2.IsValid() && p2.isLoaded)
        {
            GameObject raizP2 = p2.GetRootGameObjects().FirstOrDefault(g => g.name == "Pasillo_P2");
            Transform techo = raizP2 != null ? raizP2.transform.Find("Colisiones/Techo") : null;
            if (techo != null && techo.gameObject.activeSelf) apagados.Add(techo.gameObject);
        }

        try
        {
            foreach (GameObject g in apagados) g.SetActive(false);
            accion();
        }
        finally
        {
            foreach (GameObject g in apagados) if (g != null) g.SetActive(true);
            foreach (Scene sc in abiertas) EditorSceneManager.CloseScene(sc, true);
            if (activa.IsValid()) SceneManager.SetActiveScene(activa);
        }
    }

    // ------------------------------------------------------------------ el monstruo entra a las salas

    /// <summary>
    /// Decisión del usuario (2026-11-21): el monstruo puede entrar a las salas. Con el radio de
    /// agente de siempre (0.5) el NavMesh se come 0.5 m de cada lado de la puerta de 1.00 m y el
    /// hueco desaparece. Este menú:
    ///   · baja el radio del agente "Humanoid" a 0.30, y el voxel a 0.10 (un tercio del radio), en
    ///     ProjectSettings/NavMeshAreas y en el NavMeshAgent del monstruo,
    ///   · re-hornea con todas las salas abiertas y las hojas quitadas (ver ConPlantaAltaAbierta),
    ///   · comprueba que hay camino del pasillo al fondo de un aula de cada piso.
    /// Las hojas las abre el monstruo al llegar (EnemyBrain.HandlePuertaSala).
    /// </summary>
    [MenuItem("Tools/TurnoNocturno/Planta alta/2 - El monstruo entra a las salas (radio y NavMesh)")]
    public static void MonstruoEnSalas()
    {
        if (Application.isPlaying) { Debug.LogError("[PA] Sal de Play Mode primero."); return; }
        Scene s = SceneManager.GetActiveScene();
        if (s.path != Level01)
        {
            if (s.isDirty) { Debug.LogError("[PA] Guarda la escena abierta primero."); return; }
            s = EditorSceneManager.OpenScene(Level01, OpenSceneMode.Single);
        }

        UnityEngine.Object ajustes = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset").FirstOrDefault();
        if (ajustes != null)
        {
            var so = new SerializedObject(ajustes);
            SerializedProperty agente = so.FindProperty("m_Settings").GetArrayElementAtIndex(0);
            agente.FindPropertyRelative("agentRadius").floatValue = RadioMonstruo;
            SerializedProperty manual = agente.FindPropertyRelative("manualCellSize");
            if (manual != null) manual.boolValue = true;
            agente.FindPropertyRelative("cellSize").floatValue = RadioMonstruo / 3f;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
        }

        EnemyBrain brain = UnityEngine.Object.FindAnyObjectByType<EnemyBrain>(FindObjectsInactive.Include);
        if (brain != null && brain.TryGetComponent(out NavMeshAgent agent))
        {
            var so = new SerializedObject(agent);
            so.FindProperty("m_Radius").floatValue = RadioMonstruo;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        EditorSceneManager.MarkSceneDirty(s);
        Dev_SetupPasilloLevel01.HornearNavMesh();
        string camino = ComprobarCamino() + "; " + Camino(new Vector3(0f, 0.1f, -2.5f), new Vector3(-6f, 0.1f, -4f), "aula 101")
                        + "; " + Camino(new Vector3(0f, 3.6f, -2.5f), new Vector3(-6f, 3.6f, -4f), "aula 201")
                        + "; " + Camino(new Vector3(0f, 0.1f, 16.5f), new Vector3(-5f, 0.1f, 15.5f), "baño");
        EditorSceneManager.SaveScene(s);
        Debug.Log($"[PA] Monstruo con radio {RadioMonstruo:0.00}. {camino}");
    }

    const float RadioMonstruo = 0.30f;

    static string Camino(Vector3 desde, Vector3 hasta, string nombre)
    {
        if (!NavMesh.SamplePosition(desde, out NavMeshHit a, 1.5f, NavMesh.AllAreas)) return $"{nombre}: sin malla en el pasillo";
        if (!NavMesh.SamplePosition(hasta, out NavMeshHit b, 1.5f, NavMesh.AllAreas)) return $"{nombre}: SIN malla dentro";
        var camino = new NavMeshPath();
        NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, camino);
        return $"{nombre}: {camino.status}";
    }

    /// <summary>¿Hay camino de la planta baja al laboratorio de arriba (a su puerta)?</summary>
    static string ComprobarCamino()
    {
        var desde = new Vector3(0f, 0.1f, 10f);                 // pasillo de abajo
        var hasta = new Vector3(0.6f, Arriba + 0.1f, 15.5f);    // pasillo de arriba, frente al lab
        if (!NavMesh.SamplePosition(desde, out NavMeshHit a, 1.5f, NavMesh.AllAreas))
            return "NavMesh: no hay malla en el pasillo de abajo (?)";
        if (!NavMesh.SamplePosition(hasta, out NavMeshHit b, 1.5f, NavMesh.AllAreas))
            return "NavMesh: NO hay malla en el pasillo de arriba";
        var camino = new NavMeshPath();
        NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, camino);
        float largo = 0f;
        for (int i = 1; i < camino.corners.Length; i++) largo += Vector3.Distance(camino.corners[i - 1], camino.corners[i]);
        return $"NavMesh: camino abajo → arriba {camino.status} ({camino.corners.Length} vértices, {largo:0.0} m)";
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
