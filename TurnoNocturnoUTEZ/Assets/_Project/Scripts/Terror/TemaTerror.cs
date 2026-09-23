using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fase 7.3 — Tema de terror (2026-09-19). Las dos versiones del arte conviven:
///   · la NORMAL (como las fotos de la UTEZ) sigue en sus carpetas de siempre
///     (Art/{Materials,Textures,Models,Prefabs}/{PasilloUTEZ,AulasUTEZ,Props}), que es donde la
///     escriben los scripts de Blender y los menús del kit;
///   · la de TERROR vive en Art/Terror/: un material por cada normal (el mismo horneado con el
///     shader TurnoNocturno/Deterioro encima) y lo que solo existe en terror (basura, plafón
///     roto, texturas del deterioro, perfil de posproceso y niebla).
/// Este asset guarda los pares normal ↔ terror y cuál quedó puesta. El cambio lo hace
/// `Tools → TurnoNocturno → Tema` (Dev_TemaTerror); en cada escena, lo que solo es de terror
/// cuelga de un objeto "Terror" con CapaTerror.
/// </summary>
[CreateAssetMenu(menuName = "TurnoNocturno/Tema de terror", fileName = "TemaTerror")]
public class TemaTerror : ScriptableObject
{
    public const string Ruta = "Assets/_Project/Art/Terror/TemaTerror.asset";

    [Serializable]
    public class Par
    {
        public Material normal;
        public Material terror;
    }

    [Tooltip("Cada material normal y su versión de terror.")]
    public List<Par> materiales = new();

    [Tooltip("La versión que quedó aplicada en el proyecto (la cambia el menú Tema).")]
    public bool terrorActivo;

    Dictionary<Material, Material> _aTerror, _aNormal;

    void OnValidate() => _aTerror = _aNormal = null;

    void Indexar()
    {
        _aTerror = new Dictionary<Material, Material>();
        _aNormal = new Dictionary<Material, Material>();
        foreach (Par p in materiales)
        {
            if (p == null || p.normal == null || p.terror == null) continue;
            _aTerror[p.normal] = p.terror;
            _aNormal[p.terror] = p.normal;
        }
    }

    /// <summary>La versión de terror de un material normal (o null si no tiene).</summary>
    public Material ATerror(Material m)
    {
        if (m == null) return null;
        if (_aTerror == null) Indexar();
        return _aTerror.TryGetValue(m, out Material t) ? t : null;
    }

    /// <summary>La versión normal de un material de terror (o null si no es de terror).</summary>
    public Material ANormal(Material m)
    {
        if (m == null) return null;
        if (_aNormal == null) Indexar();
        return _aNormal.TryGetValue(m, out Material n) ? n : null;
    }

    public void Registrar(Material normal, Material terror)
    {
        foreach (Par p in materiales)
        {
            if (p.normal == normal)
            {
                p.terror = terror;
                _aTerror = _aNormal = null;
                return;
            }
        }
        materiales.Add(new Par { normal = normal, terror = terror });
        _aTerror = _aNormal = null;
    }
}
