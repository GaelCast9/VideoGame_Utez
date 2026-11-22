#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Piso y plafon de aulas, laboratorio y bloque central armados con las MISMAS piezas del
/// pasillo: loseta de 0.488 con su junta, placa de 0.49 con su reticula y la lampara
/// empotrada con su punto de luz.
///
/// Por que (2026-09-16): con losas de 2 x 2 m horneadas (BK_Floor / BK_Ceil) el piso y,
/// sobre todo, el plafon seguian viendose distintos al pasillo. En el pasillo la luz "se ve
/// dentro del techo": el punto de luz queda 1 cm bajo la placa (3.068 contra 3.0775) y la
/// ilumina en circulo, y la lampara queda al ras. Aqui se repite tal cual.
///
/// Blender exporta por sala una lista de losas (layout_aulas.json): rectangulos de piso o de
/// plafon, con huecos, y en las gradas del lab una nariz en polilinea. Cada losa se parte en
/// trozos convexos y cada trozo se llena con las losetas del pasillo en SU reticula (juntas
/// en multiplos impares de 0.25, igual que el pasillo, para que en las bocas sigan de largo).
/// Las del borde se cortan con planos: conservan su textura y llevan tapa en el corte.
/// Todo se junta en cuatro mallas por sala (Generados/) y una malla de colision.
/// </summary>
public static class Dev_LosasPasilloUTEZ
{
    const string PrefabsPasillo = "Assets/_Project/Art/Prefabs/PasilloUTEZ";
    const string MatsAulas      = "Assets/_Project/Art/Materials/AulasUTEZ";
    const string DirGenerados   = "Assets/_Project/Art/Models/AulasUTEZ/Generados";

    // cotas del pasillo (layout.json) en metros de Blender, sobre el nivel de la losa
    const double Paso = 0.5, JuntaPasillo = 0.25;
    const float ZLoseta = 0.02f, ZJunta = 0.005f, TopeLoseta = 0.04f;
    const float ZPlaca = 3.09f, ZReticula = 3.11f, ZLuz = 3.068f, BajoPlaca = 3.0775f;
    const float PlanoX = 4.52f, PlanoY = 35.52f;       // FloorGrout / CeilingGrid del pasillo
    const double MedioSlot = 0.245;                     // media placa, para saber si una lampara cabe
    const float Tol = 1e-5f;

    [Serializable]
    public class Losa
    {
        public string tipo;               // "piso" | "techo"
        public float x0, x1, y0, y1, z;   // rectangulo en planta (Blender) y nivel de la losa
        public bool anclar;               // true: las juntas en x arrancan en ancla_x (nariz de grada)
        public float ancla_x;
        public float[] frente_x;          // polilinea (x, y, x, y...) que cierra la losa por +x
        public float[] huecos;            // rectangulos (x0, x1, y0, y1, ...) sin losetas
        public bool macizo;               // la colision baja hasta 'desde' (gradas)
        public float desde;
    }

    /// <summary>Lampara de Blender (BK_LampOn / BK_LampOff), en coordenadas de Blender.</summary>
    public struct Lampara { public Vector3 pos; public bool encendida; }

    /// <summary>Algo que cuelga del plafon (clima, claraboya...): ahi no va lampara.</summary>
    public struct Obstaculo { public double x0, x1, y0, y1; public float z; }

    // ------------------------------------------------------------------ entrada

    /// <summary>
    /// Arma piso, plafon, lamparas y colision de una sala bajo 'root'. Devuelve las
    /// posiciones (mundo) de los puntos de luz de las lamparas encendidas.
    /// </summary>
    public static List<Vector3> Generar(Transform root, string sala, Losa[] losas,
                                        List<Lampara> lamparas, List<Obstaculo> obstaculos,
                                        StaticEditorFlags flags)
    {
        var luces = new List<Vector3>();
        Carpeta(DirGenerados);

        Vector3 signos = Dev_SetupPasilloUTEZ.Map(new Vector3(1f, 1f, 0f));
        float sx = Mathf.Sign(signos.x), sy = Mathf.Sign(signos.z);

        var loseta = Cargar("FloorTile");
        var junta = Cargar("FloorGrout");
        var placa = Cargar("CeilingTile");
        var reticula = Cargar("CeilingGrid");
        var pfOn = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsPasillo}/CeilingLampOn.prefab");
        var pfOff = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsPasillo}/CeilingLampOff.prefab");
        if (loseta == null || junta == null || placa == null || reticula == null || pfOn == null || pfOff == null)
        {
            Debug.LogError("[Losas] Faltan prefabs del pasillo en " + PrefabsPasillo +
                           ". Corre 'Pasillo UTEZ/1 - Crear materiales y prefabs'.");
            return luces;
        }

        var bLoseta = new Buf(); var bJunta = new Buf();
        var bPlaca = new Buf(); var bReticula = new Buf();
        var bCol = new Buf();
        var techos = new List<(Losa l, List<Trozo> t)>();
        int nTrozos = 0;

        foreach (var l in losas)
        {
            bool piso = l.tipo == "piso";
            var trozos = Partir(l);
            nTrozos += trozos.Count;
            double jx = l.anclar ? l.ancla_x : JuntaPasillo;
            foreach (var tr in trozos)
            {
                var planos = new List<Plane>();
                var tapas = new List<bool>();
                Planos(tr, sx, sy, planos, tapas);
                tr.Caja(out double xa, out double xb, out double ya, out double yb);

                int i0 = (int)Math.Floor((xa - jx) / Paso), i1 = (int)Math.Ceiling((xb - jx) / Paso);
                int j0 = (int)Math.Floor((ya - JuntaPasillo) / Paso), j1 = (int)Math.Ceiling((yb - JuntaPasillo) / Paso);
                float zp = l.z + (piso ? ZLoseta : ZPlaca);
                for (int i = i0; i < i1; i++)
                    for (int j = j0; j < j1; j++)
                    {
                        double cx = jx + Paso * (i + 0.5), cy = JuntaPasillo + Paso * (j + 0.5);
                        Colocar(piso ? loseta : placa, MapD(cx, cy, zp), Vector3.one,
                                planos, tapas, piso ? bLoseta : bPlaca);
                    }

                // la junta y la reticula del pasillo son UN plano de 4.52 x 35.52: se escala a
                // la caja del trozo (con holgura) y el recorte lo deja a medida
                Vector3 centro = MapD((xa + xb) / 2, (ya + yb) / 2, l.z + (piso ? ZJunta : ZReticula));
                var esc = new Vector3((float)((xb - xa) / PlanoX) * 1.02f, 1f,
                                      (float)((yb - ya) / PlanoY) * 1.02f);
                Colocar(piso ? junta : reticula, centro, esc, planos, tapas, piso ? bJunta : bReticula);

                float zb = piso ? (l.macizo ? l.desde : l.z - TopeLoseta) : l.z + BajoPlaca;
                float zt = piso ? l.z + TopeLoseta : l.z + BajoPlaca + 0.08f;
                Prisma(tr, zb, zt, bCol);
            }
            if (!piso) techos.Add((l, trozos));
        }

        // mallas: sin ContributeGI (las UV2 se enciman al juntar) ni BatchingStatic (ya van juntas)
        var fl = flags & ~(StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
        Malla(root, $"{sala}_Piso_Losetas", bLoseta, loseta.mat, fl);
        Malla(root, $"{sala}_Piso_Junta", bJunta, SinMapasHorneados(junta.mat, "Mat_Aula_JuntaPasillo"), fl);
        Malla(root, $"{sala}_Techo_Placas", bPlaca, placa.mat, fl);
        Malla(root, $"{sala}_Techo_Reticula", bReticula, SinMapasHorneados(reticula.mat, "Mat_Aula_ReticulaPasillo"), fl);

        var gc = new GameObject("Colision_Losas");
        gc.transform.SetParent(root, false);
        gc.AddComponent<MeshCollider>().sharedMesh = Guardar(bCol, $"{sala}_Colision", false);
        Dev_Estaticos.Marcar(gc, StaticEditorFlags.BatchingStatic);

        // lamparas: la del pasillo, en la placa libre mas cercana a la de Blender
        var grupo = new GameObject("Lamparas").transform;
        grupo.SetParent(root, false);
        var usadas = new HashSet<string>();
        int puestas = 0, movidas = 0;
        foreach (var lp in lamparas)
        {
            if (!Slot(lp.pos, techos, obstaculos, usadas, out double cx, out double cy, out float zl, out bool movida))
            {
                Debug.LogWarning($"[Losas] {sala}: la lampara de {lp.pos} no cabe en ninguna placa libre.");
                continue;
            }
            usadas.Add(Clave(cx, cy, zl));
            if (movida) movidas++;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(lp.encendida ? pfOn : pfOff, grupo);
            go.name = $"Lampara_{(lp.encendida ? "On" : "Off")}_{puestas:00}";
            go.transform.SetLocalPositionAndRotation(MapD(cx, cy, zl + ZPlaca), Quaternion.identity);
            Dev_Estaticos.Marcar(go, flags);
            if (lp.encendida) luces.Add(MapD(cx, cy, zl + ZLuz));
            puestas++;
        }

        Debug.Log($"[Losas] {sala}: {losas.Length} losas en {nTrozos} trozos | losetas {bLoseta.v.Count} v, " +
                  $"placas {bPlaca.v.Count} v | {puestas} lamparas ({movidas} movidas por un clima o la claraboya)");
        return luces;
    }

    static Vector3 MapD(double x, double y, float z) =>
        Dev_SetupPasilloUTEZ.Map(new Vector3((float)x, (float)y, z));

    static string Clave(double x, double y, float z) =>
        $"{Math.Round(x * 4)}|{Math.Round(y * 4)}|{Math.Round(z * 100)}";

    /// <summary>
    /// Placa para una lampara: la mas cercana a su posicion de Blender que quede entera dentro
    /// de un plafon del mismo nivel, libre y sin nada colgado encima. En Blender las lamparas
    /// van al centro del modulo de 2 m, que es justo donde se pusieron algunos climas.
    /// </summary>
    static bool Slot(Vector3 p, List<(Losa l, List<Trozo> t)> techos, List<Obstaculo> obst,
                     HashSet<string> usadas, out double cx, out double cy, out float zl, out bool movida)
    {
        cx = cy = 0; zl = 0; movida = false;
        double bx = Centro(p.x, JuntaPasillo), by = Centro(p.y, JuntaPasillo);
        var cand = new List<(double d, double x, double y, int orden)>();
        for (int di = -3; di <= 3; di++)
            for (int dj = -3; dj <= 3; dj++)
            {
                double x = bx + di * Paso, y = by + dj * Paso;
                double d = (x - p.x) * (x - p.x) + (y - p.y) * (y - p.y);
                cand.Add((d, x, y, (di == 0 && dj == 0) ? 0 : 1));
            }
        cand.Sort((a, b) => a.orden != b.orden ? a.orden.CompareTo(b.orden) : a.d.CompareTo(b.d));

        foreach (var c in cand)
            foreach (var (l, trozos) in techos)
            {
                if (Mathf.Abs(l.z - p.z) > 0.01f) continue;
                if (!trozos.Exists(t => t.Contiene(c.x, c.y, MedioSlot))) continue;
                if (usadas.Contains(Clave(c.x, c.y, l.z))) continue;
                bool tapada = false;
                foreach (var o in obst)
                    if (Mathf.Abs(o.z - l.z) < 0.01f && c.x + MedioSlot > o.x0 && c.x - MedioSlot < o.x1
                        && c.y + MedioSlot > o.y0 && c.y - MedioSlot < o.y1) { tapada = true; break; }
                if (tapada) continue;
                cx = c.x; cy = c.y; zl = l.z; movida = c.orden != 0;
                return true;
            }
        return false;
    }

    /// <summary>Centro de placa (junta + 0.25 + 0.5 k) mas cercano a v; en empate, el de +.</summary>
    static double Centro(double v, double junta)
    {
        double k = Math.Floor((v - junta - Paso / 2) / Paso + 0.5 + 1e-6);
        return junta + Paso / 2 + Paso * k;
    }

    // ------------------------------------------------------------ trozos convexos

    /// <summary>Poligono convexo CCW en planta de Blender; tapa[i] = el lado i es borde real.</summary>
    class Trozo
    {
        public readonly double[] x, y;
        public readonly bool[] tapa;
        public Trozo(double[] x, double[] y, bool[] tapa) { this.x = x; this.y = y; this.tapa = tapa; }

        public void Caja(out double xa, out double xb, out double ya, out double yb)
        {
            xa = ya = double.MaxValue; xb = yb = double.MinValue;
            for (int i = 0; i < x.Length; i++)
            {
                xa = Math.Min(xa, x[i]); xb = Math.Max(xb, x[i]);
                ya = Math.Min(ya, y[i]); yb = Math.Max(yb, y[i]);
            }
        }

        /// <summary>Dentro del trozo, a 'margen' de sus bordes reales (los internos no cuentan).</summary>
        public bool Contiene(double px, double py, double margen)
        {
            for (int i = 0; i < x.Length; i++)
            {
                int j = (i + 1) % x.Length;
                double dx = x[j] - x[i], dy = y[j] - y[i], len = Math.Sqrt(dx * dx + dy * dy);
                if (len < 1e-9) continue;
                double dist = (-dy * (px - x[i]) + dx * (py - y[i])) / len;   // izquierda = dentro
                if (dist < (tapa[i] ? margen - 1e-6 : -1e-6)) return false;
            }
            return true;
        }
    }

    static List<Trozo> Partir(Losa l)
    {
        var r = new List<Trozo>();

        // nariz de grada: un trapecio por cada tramo recto de la polilinea
        if (l.frente_x != null && l.frente_x.Length >= 4)
        {
            var cortes = new SortedSet<double> { l.y0, l.y1 };
            for (int i = 1; i < l.frente_x.Length; i += 2)
                if (l.frente_x[i] > l.y0 + 1e-4 && l.frente_x[i] < l.y1 - 1e-4) cortes.Add(l.frente_x[i]);
            var ys = new List<double>(cortes);
            for (int k = 0; k + 1 < ys.Count; k++)
            {
                double ya = ys[k], yb = ys[k + 1];
                r.Add(new Trozo(
                    new[] { l.x0, FrenteEn(l.frente_x, ya), FrenteEn(l.frente_x, yb), (double)l.x0 },
                    new[] { ya, ya, yb, yb },
                    new[] { k == 0, true, k + 2 == ys.Count, true }));
            }
            return r;
        }

        // rectangulo menos huecos: reticula de los cantos, sin las celdas de hueco
        int nh = l.huecos != null ? l.huecos.Length / 4 : 0;
        var sxs = new SortedSet<double> { l.x0, l.x1 };
        var sys = new SortedSet<double> { l.y0, l.y1 };
        for (int h = 0; h < nh; h++)
        {
            for (int e = 0; e < 2; e++) { double v = l.huecos[4 * h + e]; if (v > l.x0 && v < l.x1) sxs.Add(v); }
            for (int e = 2; e < 4; e++) { double v = l.huecos[4 * h + e]; if (v > l.y0 && v < l.y1) sys.Add(v); }
        }
        var X = new List<double>(sxs);
        var Y = new List<double>(sys);
        bool Vacio(int i, int j)
        {
            if (i < 0 || j < 0 || i + 1 >= X.Count || j + 1 >= Y.Count) return true;   // fuera de la losa
            double cx = (X[i] + X[i + 1]) / 2, cy = (Y[j] + Y[j + 1]) / 2;
            for (int h = 0; h < nh; h++)
                if (cx > l.huecos[4 * h] && cx < l.huecos[4 * h + 1] &&
                    cy > l.huecos[4 * h + 2] && cy < l.huecos[4 * h + 3]) return true;
            return false;
        }
        for (int i = 0; i + 1 < X.Count; i++)
            for (int j = 0; j + 1 < Y.Count; j++)
            {
                if (Vacio(i, j)) continue;
                r.Add(new Trozo(
                    new[] { X[i], X[i + 1], X[i + 1], X[i] },
                    new[] { Y[j], Y[j], Y[j + 1], Y[j + 1] },
                    new[] { Vacio(i, j - 1), Vacio(i + 1, j), Vacio(i, j + 1), Vacio(i - 1, j) }));
            }
        return r;
    }

    /// <summary>x de la polilinea (ordenada por y) a la altura y.</summary>
    static double FrenteEn(float[] p, double y)
    {
        int n = p.Length / 2;
        if (y <= p[1]) return p[0];
        for (int i = 0; i + 1 < n; i++)
        {
            double ya = p[2 * i + 1], yb = p[2 * i + 3];
            if (y <= yb + 1e-9)
            {
                double t = yb - ya > 1e-9 ? (y - ya) / (yb - ya) : 1.0;
                return p[2 * i] + t * (p[2 * i + 2] - p[2 * i]);
            }
        }
        return p[2 * (n - 1)];
    }

    /// <summary>
    /// Semiplanos del trozo en espacio de Unity. En Blender, a*x + b*y + c >= 0 es "dentro"
    /// (normal izquierda de cada lado CCW); con unity = (sx*bx, bz, sy*by) queda la normal
    /// (a*sx, 0, b*sy) y la misma distancia.
    /// </summary>
    static void Planos(Trozo t, float sx, float sy, List<Plane> planos, List<bool> tapas)
    {
        for (int i = 0; i < t.x.Length; i++)
        {
            int j = (i + 1) % t.x.Length;
            double dx = t.x[j] - t.x[i], dy = t.y[j] - t.y[i], len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-9) continue;
            double a = -dy / len, b = dx / len;
            double c = -(a * t.x[i] + b * t.y[i]);
            planos.Add(new Plane(new Vector3((float)(a * sx), 0f, (float)(b * sy)), (float)c));
            tapas.Add(t.tapa[i]);
        }
    }

    // ------------------------------------------------------------ piezas del pasillo

    class Fuente
    {
        public Vector3[] v, n;
        public Vector4[] t;
        public Vector2[] uv;
        public int[] tri;
        public Vector3 min, max;
        public Vector2 uvCanto;      // uv de un canto de la pieza: color de las tapas
        public Material mat;
    }

    /// <summary>La malla del prefab del pasillo, ya en espacio del prefab (Y arriba, metros).</summary>
    static Fuente Cargar(string prefab)
    {
        var pf = AssetDatabase.LoadAssetAtPath<GameObject>($"{PrefabsPasillo}/{prefab}.prefab");
        if (pf == null) return null;
        var tmp = (GameObject)PrefabUtility.InstantiatePrefab(pf);
        try
        {
            tmp.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            tmp.transform.localScale = Vector3.one;
            var mf = tmp.GetComponentInChildren<MeshFilter>();
            var mr = mf != null ? mf.GetComponent<MeshRenderer>() : null;
            if (mf == null || mf.sharedMesh == null || mr == null) return null;

            var m = mf.sharedMesh;
            Matrix4x4 M = mf.transform.localToWorldMatrix;
            Matrix4x4 N = M.inverse.transpose;
            bool espejo = M.determinant < 0f;

            var vs = m.vertices; var ns = m.normals; var ts = m.tangents; var uvs = m.uv;
            var f = new Fuente
            {
                v = new Vector3[vs.Length], n = new Vector3[vs.Length],
                t = new Vector4[vs.Length], uv = new Vector2[vs.Length],
                mat = mr.sharedMaterial,
            };
            f.min = Vector3.positiveInfinity; f.max = Vector3.negativeInfinity;
            for (int i = 0; i < vs.Length; i++)
            {
                f.v[i] = M.MultiplyPoint3x4(vs[i]);
                f.n[i] = N.MultiplyVector(ns[i]).normalized;
                Vector4 t0 = ts.Length == vs.Length ? ts[i] : new Vector4(1f, 0f, 0f, 1f);
                Vector3 tt = M.MultiplyVector(t0).normalized;
                f.t[i] = new Vector4(tt.x, tt.y, tt.z, espejo ? -t0.w : t0.w);
                f.uv[i] = uvs.Length == vs.Length ? uvs[i] : Vector2.zero;
                f.min = Vector3.Min(f.min, f.v[i]);
                f.max = Vector3.Max(f.max, f.v[i]);
            }
            f.tri = m.triangles;
            if (espejo)
                for (int k = 0; k < f.tri.Length; k += 3)
                    (f.tri[k + 1], f.tri[k + 2]) = (f.tri[k + 2], f.tri[k + 1]);

            // canto: un vertice de cara lateral a media altura
            float medio = (f.min.y + f.max.y) / 2f, mejor = float.MaxValue;
            for (int i = 0; i < vs.Length; i++)
                if (Mathf.Abs(f.n[i].y) < 0.2f && Mathf.Abs(f.v[i].y - medio) < mejor)
                {
                    mejor = Mathf.Abs(f.v[i].y - medio);
                    f.uvCanto = f.uv[i];
                }
            return f;
        }
        finally { UnityEngine.Object.DestroyImmediate(tmp); }
    }

    /// <summary>
    /// Copia del material del pasillo sin AO ni normal: los de la junta y la reticula estan
    /// horneados con las losetas del pasillo y, escalados, marcarian juntas que no existen.
    /// (El AO de URP solo toca la luz ambiental, que aqui es casi nada.)
    /// </summary>
    static Material SinMapasHorneados(Material src, string nombre)
    {
        // (2026-11-21) Con el proyecto en terror, la pieza del pasillo ya trae el material de
        // terror y se copiaba ese shader a este material, que es el de la versión NORMAL. Se copia
        // siempre de la normal; la escena pasa a la de terror con el tema (CambiarRenderers).
        src = Dev_TemaTerror.VersionNormal(src);
        string ruta = $"{MatsAulas}/{nombre}.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (m == null)
        {
            m = new Material(src) { name = nombre };
            AssetDatabase.CreateAsset(m, ruta);
        }
        else
        {
            m.shader = src.shader;
            m.CopyPropertiesFromMaterial(src);
        }
        m.shaderKeywords = src.shaderKeywords;
        if (m.HasProperty("_OcclusionMap")) m.SetTexture("_OcclusionMap", null);
        if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", null);
        m.DisableKeyword("_OCCLUSIONMAP");
        m.DisableKeyword("_NORMALMAP");
        EditorUtility.SetDirty(m);
        return m;
    }

    // ------------------------------------------------------------ recorte

    struct V { public Vector3 p, n; public Vector4 t; public Vector2 uv; }

    class Buf
    {
        public readonly List<Vector3> v = new();
        public readonly List<Vector3> n = new();
        public readonly List<Vector4> t = new();
        public readonly List<Vector2> uv = new();
        public readonly List<int> tri = new();
        public void Add(in V a) { v.Add(a.p); n.Add(a.n); t.Add(a.t); uv.Add(a.uv); }
    }

    static V Tomar(Fuente f, int i, Vector3 pos, Vector3 esc)
    {
        V r;
        r.p = pos + Vector3.Scale(f.v[i], esc);
        r.n = new Vector3(f.n[i].x / esc.x, f.n[i].y / esc.y, f.n[i].z / esc.z).normalized;
        Vector3 tt = Vector3.Scale(f.t[i], esc).normalized;
        r.t = new Vector4(tt.x, tt.y, tt.z, f.t[i].w);
        r.uv = f.uv[i];
        return r;
    }

    static V Mezcla(in V a, in V b, float k)
    {
        V r;
        r.p = Vector3.Lerp(a.p, b.p, k);
        r.n = Vector3.Lerp(a.n, b.n, k).normalized;
        Vector3 tt = Vector3.Lerp(a.t, b.t, k).normalized;
        r.t = new Vector4(tt.x, tt.y, tt.z, a.t.w);
        r.uv = Vector2.Lerp(a.uv, b.uv, k);
        return r;
    }

    /// <summary>Pone una pieza (posicion y escala en Unity) recortada por los planos del trozo.</summary>
    static void Colocar(Fuente f, Vector3 pos, Vector3 esc, List<Plane> planos, List<bool> tapas, Buf buf)
    {
        Vector3 a = pos + Vector3.Scale(f.min, esc), b = pos + Vector3.Scale(f.max, esc);
        var corta = new List<int>();
        for (int k = 0; k < planos.Count; k++)
        {
            Rango(planos[k], a, b, out float dmin, out float dmax);
            if (dmax <= Tol) return;               // entera fuera del trozo
            if (dmin < -Tol) corta.Add(k);
        }

        int nv = f.v.Length;
        if (corta.Count == 0)
        {
            int b0 = buf.v.Count;
            for (int i = 0; i < nv; i++) buf.Add(Tomar(f, i, pos, esc));
            for (int i = 0; i < f.tri.Length; i++) buf.tri.Add(b0 + f.tri[i]);
            return;
        }

        var puesta = new V[nv];
        for (int i = 0; i < nv; i++) puesta[i] = Tomar(f, i, pos, esc);

        var poli = new List<V>(9);
        var aux = new List<V>(9);
        for (int ti = 0; ti < f.tri.Length; ti += 3)
        {
            poli.Clear();
            poli.Add(puesta[f.tri[ti]]); poli.Add(puesta[f.tri[ti + 1]]); poli.Add(puesta[f.tri[ti + 2]]);
            foreach (int k in corta)
            {
                Recortar(poli, planos[k], aux);
                (poli, aux) = (aux, poli);
                if (poli.Count < 3) break;
            }
            if (poli.Count < 3) continue;
            int b0 = buf.v.Count;
            foreach (var q in poli) buf.Add(q);
            for (int j = 1; j + 1 < poli.Count; j++) { buf.tri.Add(b0); buf.tri.Add(b0 + j); buf.tri.Add(b0 + j + 1); }
        }

        foreach (int k in corta)
            if (tapas[k]) Tapa(puesta, f, planos, corta, k, buf);
    }

    static void Rango(Plane pl, Vector3 a, Vector3 b, out float dmin, out float dmax)
    {
        Vector3 n = pl.normal;
        dmin = dmax = pl.distance;
        for (int e = 0; e < 3; e++)
        {
            float u = n[e] * a[e], w = n[e] * b[e];
            dmin += Mathf.Min(u, w);
            dmax += Mathf.Max(u, w);
        }
    }

    /// <summary>Sutherland-Hodgman contra un plano: se queda con lo que tiene distancia >= 0.</summary>
    static void Recortar(List<V> ent, Plane pl, List<V> sal)
    {
        sal.Clear();
        int c = ent.Count;
        for (int i = 0; i < c; i++)
        {
            V a = ent[i], b = ent[(i + 1) % c];
            float da = pl.GetDistanceToPoint(a.p), db = pl.GetDistanceToPoint(b.p);
            bool ina = da >= -Tol, inb = db >= -Tol;
            if (ina) sal.Add(a);
            // el cruce solo si no es un vertice que ya esta en el plano
            if (ina != inb && ((ina && da > Tol) || (inb && db > Tol)))
                sal.Add(Mezcla(a, b, da / (da - db)));
        }
    }

    /// <summary>Tapa del corte: la seccion de la pieza en el plano k, recortada por los demas.</summary>
    static void Tapa(V[] puesta, Fuente f, List<Plane> planos, List<int> corta, int k, Buf buf)
    {
        Plane pl = planos[k];
        var pts = new List<Vector3>();
        for (int ti = 0; ti < f.tri.Length; ti += 3)
            for (int e = 0; e < 3; e++)
            {
                Vector3 a = puesta[f.tri[ti + e]].p, b = puesta[f.tri[ti + (e + 1) % 3]].p;
                float da = pl.GetDistanceToPoint(a), db = pl.GetDistanceToPoint(b);
                if (Mathf.Abs(da) <= Tol) pts.Add(a);
                else if ((da > Tol && db < -Tol) || (da < -Tol && db > Tol))
                    pts.Add(Vector3.Lerp(a, b, da / (da - db)));
            }
        if (pts.Count < 3) return;

        Vector3 nrm = pl.normal;
        Vector3 u = Vector3.Cross(Vector3.up, nrm).normalized;     // horizontal, dentro del plano
        var casco = Casco(pts, u);
        if (casco.Count < 3) return;

        var poli = new List<V>(casco.Count + 4);
        var tan = new Vector4(u.x, u.y, u.z, 1f);
        foreach (var q in casco) poli.Add(new V { p = q, n = -nrm, t = tan, uv = f.uvCanto });
        var aux = new List<V>(casco.Count + 4);
        foreach (int j in corta)
        {
            if (j == k) continue;
            Recortar(poli, planos[j], aux);
            (poli, aux) = (aux, poli);
            if (poli.Count < 3) return;
        }

        // la tapa mira hacia afuera del trozo (-nrm); Unity: cara frontal = Cross(b-a, c-a)
        Vector3 newell = Vector3.zero;
        for (int i = 0; i < poli.Count; i++)
            newell += Vector3.Cross(poli[i].p, poli[(i + 1) % poli.Count].p);
        bool invertir = Vector3.Dot(newell, -nrm) < 0f;

        int b0 = buf.v.Count;
        foreach (var q in poli) buf.Add(q);
        for (int j = 1; j + 1 < poli.Count; j++)
        {
            buf.tri.Add(b0);
            buf.tri.Add(b0 + (invertir ? j + 1 : j));
            buf.tri.Add(b0 + (invertir ? j : j + 1));
        }
    }

    /// <summary>Casco convexo (cadena monotona) de puntos de un plano vertical, en (u, y).</summary>
    static List<Vector3> Casco(List<Vector3> pts, Vector3 u)
    {
        var q = new List<(float s, float t, Vector3 p)>(pts.Count);
        foreach (var p in pts) q.Add((Vector3.Dot(p, u), p.y, p));
        q.Sort((a, b) => a.s != b.s ? a.s.CompareTo(b.s) : a.t.CompareTo(b.t));

        var unicos = new List<(float s, float t, Vector3 p)>(q.Count);
        foreach (var a in q)
            if (unicos.Count == 0 || Mathf.Abs(a.s - unicos[unicos.Count - 1].s) > 1e-5f
                                  || Mathf.Abs(a.t - unicos[unicos.Count - 1].t) > 1e-5f)
                unicos.Add(a);
        var h = new List<(float s, float t, Vector3 p)>();
        if (unicos.Count < 3) return new List<Vector3>();

        static float Giro((float s, float t, Vector3 p) o, (float s, float t, Vector3 p) a, (float s, float t, Vector3 p) b)
            => (a.s - o.s) * (b.t - o.t) - (a.t - o.t) * (b.s - o.s);

        foreach (var p in unicos)
        {
            while (h.Count >= 2 && Giro(h[h.Count - 2], h[h.Count - 1], p) <= 1e-10f) h.RemoveAt(h.Count - 1);
            h.Add(p);
        }
        int abajo = h.Count + 1;
        for (int i = unicos.Count - 2; i >= 0; i--)
        {
            var p = unicos[i];
            while (h.Count >= abajo && Giro(h[h.Count - 2], h[h.Count - 1], p) <= 1e-10f) h.RemoveAt(h.Count - 1);
            h.Add(p);
        }
        h.RemoveAt(h.Count - 1);

        var r = new List<Vector3>(h.Count);
        foreach (var x in h) r.Add(x.p);
        return r;
    }

    // ------------------------------------------------------------ colision y salida

    /// <summary>Prisma del trozo entre zb y zt (en Blender), con las caras hacia afuera.</summary>
    static void Prisma(Trozo tr, float zb, float zt, Buf b)
    {
        int n = tr.x.Length, b0 = b.v.Count;
        for (int i = 0; i < n; i++) b.v.Add(MapD(tr.x[i], tr.y[i], zb));
        for (int i = 0; i < n; i++) b.v.Add(MapD(tr.x[i], tr.y[i], zt));
        for (int i = 1; i + 1 < n; i++)
        {
            Tri(b, b0 + n, b0 + n + i, b0 + n + i + 1, Vector3.up);
            Tri(b, b0, b0 + i, b0 + i + 1, Vector3.down);
        }
        for (int i = 0; i < n; i++)
        {
            int j = (i + 1) % n;
            // CCW en Blender: afuera es la normal derecha (dy, -dx)
            Vector3 afuera = Dev_SetupPasilloUTEZ.Map(new Vector3(
                (float)(tr.y[j] - tr.y[i]), (float)(tr.x[i] - tr.x[j]), 0f));
            Tri(b, b0 + i, b0 + j, b0 + n + j, afuera);
            Tri(b, b0 + i, b0 + n + j, b0 + n + i, afuera);
        }
    }

    static void Tri(Buf b, int i0, int i1, int i2, Vector3 hacia)
    {
        Vector3 c = Vector3.Cross(b.v[i1] - b.v[i0], b.v[i2] - b.v[i0]);
        b.tri.Add(i0);
        if (Vector3.Dot(c, hacia) >= 0f) { b.tri.Add(i1); b.tri.Add(i2); }
        else { b.tri.Add(i2); b.tri.Add(i1); }
    }

    static void Malla(Transform root, string nombre, Buf b, Material mat, StaticEditorFlags flags)
    {
        if (b.v.Count == 0) return;
        var go = new GameObject(nombre);
        go.transform.SetParent(root, false);
        go.AddComponent<MeshFilter>().sharedMesh = Guardar(b, nombre, true);
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        Dev_Estaticos.Marcar(go, flags);
    }

    /// <summary>Guarda la malla como asset; si ya existe se rellena la misma (mismo GUID).</summary>
    static Mesh Guardar(Buf b, string nombre, bool render)
    {
        string ruta = $"{DirGenerados}/{nombre}.asset";
        var m = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        bool nueva = m == null;
        if (nueva) m = new Mesh();
        m.Clear();
        m.name = nombre;
        m.indexFormat = b.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
        m.SetVertices(b.v);
        if (render)
        {
            m.SetNormals(b.n);
            m.SetTangents(b.t);
            m.SetUVs(0, b.uv);
        }
        m.SetTriangles(b.tri, 0, true);
        if (!render) m.RecalculateNormals();
        m.RecalculateBounds();
        if (nueva) AssetDatabase.CreateAsset(m, ruta);
        else EditorUtility.SetDirty(m);
        return m;
    }

    static void Carpeta(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string padre = Path.GetDirectoryName(path).Replace("\\", "/");
        Carpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(path));
    }
}
#endif
