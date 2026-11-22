using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Hace brillar un objeto que se puede recoger (2026-11-22, pedido del usuario: "que se iluminen
/// los objetos que están tirados, para identificar que se pueden agarrar").
///
/// Lo agrega <see cref="ItemPickup"/> solo: no hay que tocar las escenas. Por cada MeshRenderer
/// del objeto crea un hijo "Brillo" con la misma malla y el sombreador
/// <c>Resources/Shaders/BrilloObjeto</c>: una capa que suma luz cálida en el borde. Así se ve
/// la silueta del objeto aunque esté a oscuras, y no cambia sus materiales.
///
/// El brillo late despacio y se apaga con la distancia (pleno hasta <see cref="distanciaPlena"/>,
/// nada desde <see cref="distanciaMax"/>): de lejos el pasillo sigue a oscuras. Las paredes lo
/// tapan (ZTest): no se ve a través de nada.
/// </summary>
[DisallowMultipleComponent]
public class BrilloObjeto : MonoBehaviour
{
    [SerializeField] float intensidad = 1.9f;
    [SerializeField] float distanciaPlena = 6f;
    [SerializeField] float distanciaMax = 15f;
    [SerializeField] float velocidadLatido = 2.4f;

    /// <summary>Se puede apagar para todos (pruebas, capturas).</summary>
    public static bool Activo = true;

    static Material s_material;
    static readonly int IdIntensidad = Shader.PropertyToID("_Intensidad");

    readonly List<MeshRenderer> _capas = new();
    MaterialPropertyBlock _bloque;
    float _fase;
    Transform _camara;

    void Start()
    {
        if (!Material())
        {
            enabled = false;
            return;
        }

        foreach (MeshRenderer origen in GetComponentsInChildren<MeshRenderer>())
        {
            if (!origen.enabled || origen.gameObject.name == "Brillo")
                continue;
            MeshFilter filtro = origen.GetComponent<MeshFilter>();
            if (filtro == null || filtro.sharedMesh == null)
                continue;

            var capa = new GameObject("Brillo") { layer = origen.gameObject.layer };
            capa.transform.SetParent(origen.transform, false);
            capa.AddComponent<MeshFilter>().sharedMesh = filtro.sharedMesh;
            var r = capa.AddComponent<MeshRenderer>();
            var mats = new Material[Mathf.Max(1, filtro.sharedMesh.subMeshCount)];
            for (int i = 0; i < mats.Length; i++) mats[i] = s_material;
            r.sharedMaterials = mats;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            r.enabled = false;
            _capas.Add(r);
        }

        _bloque = new MaterialPropertyBlock();
        _fase = Random.value * Mathf.PI * 2f;
        if (_capas.Count == 0)
            enabled = false;
    }

    static bool Material()
    {
        if (s_material != null)
            return true;
        Shader sombreador = Resources.Load<Shader>("Shaders/BrilloObjeto");
        if (sombreador == null)
            sombreador = Shader.Find("TurnoNocturno/BrilloObjeto");
        if (sombreador == null || !sombreador.isSupported)
        {
            Debug.LogWarning("[BrilloObjeto] No está el sombreador Resources/Shaders/BrilloObjeto: los objetos no brillan.");
            return false;
        }
        s_material = new Material(sombreador) { name = "BrilloObjeto (juego)", hideFlags = HideFlags.HideAndDontSave };
        return true;
    }

    void LateUpdate()
    {
        if (_camara == null)
        {
            Camera c = Camera.main;
            if (c == null) return;
            _camara = c.transform;
        }

        float d = Vector3.Distance(_camara.position, transform.position);
        float cerca = 1f - Mathf.InverseLerp(distanciaPlena, distanciaMax, d);
        float latido = 0.62f + 0.38f * Mathf.Sin(Time.time * velocidadLatido + _fase);
        float k = Activo ? intensidad * cerca * latido : 0f;
        bool ver = k > 0.01f;

        if (ver) _bloque.SetFloat(IdIntensidad, k);
        for (int i = 0; i < _capas.Count; i++)
        {
            MeshRenderer r = _capas[i];
            if (r == null) continue;
            r.enabled = ver;
            if (ver) r.SetPropertyBlock(_bloque);
        }
    }
}
