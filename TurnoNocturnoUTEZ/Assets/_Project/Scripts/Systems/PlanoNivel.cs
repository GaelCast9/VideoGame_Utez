using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

/// <summary>
/// El plano del nivel, sacado del NavMesh (2026-11-22, para el mapa que pidió el usuario).
///
/// El NavMesh ya es "por dónde se puede caminar": se hornea con todas las salas y la planta alta
/// abiertas (Dev_SetupPasilloLevel01.HornearNavMesh), así que tiene el edificio entero aunque una
/// sala no esté cargada. Se pinta en una textura por planta:
///   · lo caminable en papel claro, con una línea de tinta en el borde (las paredes y los muebles),
///   · la escalera rayada, en las dos plantas.
/// Lo que está a más de <see cref="AlturaPlantaAlta"/> es la planta alta (la misma regla que usa la
/// IA para "mismo piso"). Un nivel sin planta alta (el estacionamiento) tiene una sola planta.
///
/// Se arma la primera vez que se pide en cada escena (unos milisegundos) y se guarda.
/// </summary>
public class PlanoNivel
{
    public const float AlturaPlantaAlta = 1.75f;

    const float Margen = 3f;
    const float MaxPx = 1024f;
    const float MaxPxPorMetro = 8f;

    static PlanoNivel s_actual;
    static Scene s_escena;

    public bool Vacio { get; private set; } = true;
    public int Pisos { get; private set; } = 1;
    public float MinX { get; private set; }
    public float MinZ { get; private set; }
    public float MaxX { get; private set; }
    public float MaxZ { get; private set; }
    public Texture2D[] Texturas { get; private set; }
    /// <summary>Centro de cada escalera (y = la altura media de la escalera).</summary>
    public List<Vector3> Escaleras { get; } = new();

    public static int Piso(float y) => y >= AlturaPlantaAlta ? 1 : 0;

    /// <summary>El plano de la escena activa (se arma la primera vez).</summary>
    public static PlanoNivel Actual
    {
        get
        {
            Scene activa = SceneManager.GetActiveScene();
            if (s_actual == null || s_escena != activa)
            {
                s_actual?.Liberar();
                s_actual = Construir();
                s_escena = activa;
            }
            return s_actual;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        s_actual = null;
        s_escena = default;
    }

    /// <summary>Piso de un punto en este plano (con una planta, siempre 0).</summary>
    public int PisoDe(Vector3 p) => Pisos > 1 ? Piso(p.y) : 0;

    /// <summary>La escalera más cercana a un punto (en planta), o null si no hay.</summary>
    public Vector3? EscaleraCercana(Vector3 p)
    {
        Vector3? mejor = null;
        float d = float.MaxValue;
        foreach (Vector3 e in Escaleras)
        {
            float x = e.x - p.x, z = e.z - p.z;
            float dd = x * x + z * z;
            if (dd < d) { d = dd; mejor = e; }
        }
        return mejor;
    }

    void Liberar()
    {
        if (Texturas == null) return;
        foreach (Texture2D t in Texturas)
            if (t != null) Object.Destroy(t);
    }

    // ------------------------------------------------------------------ construir

    static PlanoNivel Construir()
    {
        var p = new PlanoNivel();
        NavMeshTriangulation tri = NavMesh.CalculateTriangulation();
        int n = tri.indices.Length / 3;
        if (n == 0)
            return p;

        Vector3[] v = tri.vertices;
        int[] idx = tri.indices;
        bool[] usar = Alcanzables(v, idx, n);

        float minX = float.MaxValue, minZ = float.MaxValue, maxX = float.MinValue, maxZ = float.MinValue;
        float areaAlta = 0f;
        for (int i = 0; i < n; i++)
        {
            if (!usar[i]) continue;
            Vector3 a = v[idx[i * 3]], b = v[idx[i * 3 + 1]], c = v[idx[i * 3 + 2]];
            minX = Mathf.Min(minX, Mathf.Min(a.x, Mathf.Min(b.x, c.x)));
            maxX = Mathf.Max(maxX, Mathf.Max(a.x, Mathf.Max(b.x, c.x)));
            minZ = Mathf.Min(minZ, Mathf.Min(a.z, Mathf.Min(b.z, c.z)));
            maxZ = Mathf.Max(maxZ, Mathf.Max(a.z, Mathf.Max(b.z, c.z)));
            if ((a.y + b.y + c.y) / 3f > AlturaPlantaAlta + 0.85f)
                areaAlta += AreaPlanta(a, b, c);
        }
        p.Pisos = areaAlta > 20f ? 2 : 1;

        minX -= Margen; minZ -= Margen; maxX += Margen; maxZ += Margen;
        float ppm = Mathf.Min(MaxPxPorMetro, MaxPx / Mathf.Max(maxX - minX, maxZ - minZ));
        int w = Mathf.Max(8, Mathf.CeilToInt((maxX - minX) * ppm));
        int h = Mathf.Max(8, Mathf.CeilToInt((maxZ - minZ) * ppm));
        p.MinX = minX; p.MinZ = minZ;
        p.MaxX = minX + w / ppm; p.MaxZ = minZ + h / ppm;

        // 0 = nada, 1 = se camina, 2 = escalera
        var celdas = new byte[p.Pisos][];
        for (int f = 0; f < p.Pisos; f++) celdas[f] = new byte[w * h];

        // la planta alta se recorta píxel por píxel a sus salas y a la escalera: arriba del
        // vestíbulo y del ala de Soporte (de una planta) el NavMesh también cubre el techo
        bool[] mascaraAlta = p.Pisos > 1 ? MascaraPlantaAlta(v, idx, n, usar, w, h, minX, minZ, ppm) : null;

        var escalones = new List<(Vector3 centro, float area)>();
        for (int i = 0; i < n; i++)
        {
            if (!usar[i]) continue;
            Vector3 a = v[idx[i * 3]], b = v[idx[i * 3 + 1]], c = v[idx[i * 3 + 2]];
            float y = (a.y + b.y + c.y) / 3f;
            Vector2 pa = new((a.x - minX) * ppm, (a.z - minZ) * ppm);
            Vector2 pb = new((b.x - minX) * ppm, (b.z - minZ) * ppm);
            Vector2 pc = new((c.x - minX) * ppm, (c.z - minZ) * ppm);

            bool escalera = p.Pisos > 1 && y > 1.0f && y < AlturaPlantaAlta + 0.75f;
            if (escalera)
            {
                escalones.Add(((a + b + c) / 3f, AreaPlanta(a, b, c)));
                for (int f = 0; f < p.Pisos; f++) Rasterizar(celdas[f], w, h, pa, pb, pc, 2);
            }
            else
            {
                int f = p.Pisos > 1 ? Piso(y) : 0;
                Rasterizar(celdas[f], w, h, pa, pb, pc, 1, f == 1 ? mascaraAlta : null);
            }
        }

        AgruparEscaleras(escalones, p.Escaleras);

        p.Texturas = new Texture2D[p.Pisos];
        for (int f = 0; f < p.Pisos; f++)
            p.Texturas[f] = Pintar(celdas[f], w, h);
        p.Vacio = false;
        Debug.Log($"[PlanoNivel] {SceneManager.GetActiveScene().name}: {n} triángulos, {p.Pisos} planta(s), {w}×{h} px ({ppm:0.0} px/m), {p.Escaleras.Count} escalera(s).");
        return p;
    }

    /// <summary>
    /// Qué triángulos entran al plano. El NavMesh también se hornea donde nadie llega: el techo del
    /// edificio en el nivel 3 (hasta 7.8 m) o la cubierta de un mueble. Entran el pedazo conectado
    /// al jugador (triángulos que comparten vértices) y los pedazos grandes que estén a la altura
    /// de ese (por si una puerta cerrada al hornear separó una sala).
    /// </summary>
    static bool[] Alcanzables(Vector3[] v, int[] idx, int n)
    {
        var padre = new int[n];
        for (int i = 0; i < n; i++) padre[i] = i;
        int Raiz(int i) { while (padre[i] != i) { padre[i] = padre[padre[i]]; i = padre[i]; } return i; }

        // vértices a 5 cm: los bordes de dos losetas del NavMesh repiten la misma posición
        var primero = new Dictionary<Vector3Int, int>();
        for (int t = 0; t < n; t++)
        {
            for (int k = 0; k < 3; k++)
            {
                Vector3 p = v[idx[t * 3 + k]];
                var clave = new Vector3Int(Mathf.RoundToInt(p.x * 20f), Mathf.RoundToInt(p.y * 20f), Mathf.RoundToInt(p.z * 20f));
                if (primero.TryGetValue(clave, out int otro))
                {
                    int ra = Raiz(t), rb = Raiz(otro);
                    if (ra != rb) padre[rb] = ra;
                }
                else primero[clave] = t;
            }
        }

        var area = new Dictionary<int, float>();
        var bajo = new Dictionary<int, float>();
        var alto = new Dictionary<int, float>();
        var medio = new float[n];
        for (int t = 0; t < n; t++)
        {
            Vector3 a = v[idx[t * 3]], b = v[idx[t * 3 + 1]], c = v[idx[t * 3 + 2]];
            int r = Raiz(t);
            float y = (a.y + b.y + c.y) / 3f;
            medio[t] = y;
            area.TryGetValue(r, out float ar);
            area[r] = ar + AreaPlanta(a, b, c);
            bajo[r] = bajo.TryGetValue(r, out float lo) ? Mathf.Min(lo, y) : y;
            alto[r] = alto.TryGetValue(r, out float hi) ? Mathf.Max(hi, y) : y;
        }

        // el pedazo del jugador (o el más grande)
        int principal = -1;
        PlayerMotor jugador = Object.FindAnyObjectByType<PlayerMotor>();
        if (jugador != null)
        {
            Vector3 pj = jugador.transform.position;
            float mejor = float.MaxValue;
            for (int t = 0; t < n; t++)
            {
                Vector3 c = (v[idx[t * 3]] + v[idx[t * 3 + 1]] + v[idx[t * 3 + 2]]) / 3f;
                float d = (c - pj).sqrMagnitude;
                if (d < mejor) { mejor = d; principal = Raiz(t); }
            }
        }
        if (principal < 0)
        {
            float mayor = -1f;
            foreach (var kv in area)
                if (kv.Value > mayor) { mayor = kv.Value; principal = kv.Key; }
        }

        float min = bajo[principal] - 0.6f, max = alto[principal] + 0.6f;
        var usar = new bool[n];
        int fuera = 0;
        for (int t = 0; t < n; t++)
        {
            int r = Raiz(t);
            usar[t] = r == principal || (area[r] >= 6f && medio[t] >= min && medio[t] <= max);
            if (!usar[t]) fuera++;
        }
        if (fuera > 0)
            Debug.Log($"[PlanoNivel] {fuera} triángulos del NavMesh quedan fuera del plano (donde no se llega).");
        return usar;
    }

    /// <summary>Las cajas de las salas de la planta alta (CargadorSalas). Arriba del vestíbulo y
    /// del ala de Soporte (de una planta) el NavMesh también cubre el techo: eso no es planta alta.</summary>
    static List<Bounds> CajasPlantaAlta()
    {
        var cajas = new List<Bounds>();
        CargadorSalas c = CargadorSalas.Instancia != null ? CargadorSalas.Instancia : Object.FindAnyObjectByType<CargadorSalas>();
        if (c == null) return cajas;
        foreach (CargadorSalas.Sala s in c.Salas)
        {
            if (s.centro.y - s.tam.y * 0.5f + 0.3f < AlturaPlantaAlta) continue;
            var b = new Bounds(s.centro, s.tam);
            b.Expand(new Vector3(1f, 2f, 1f));
            cajas.Add(b);
        }
        return cajas;
    }

    /// <summary>Los píxeles donde puede haber planta alta: dentro de sus salas y a 3 m de la
    /// escalera (su remate). null = sin salas registradas, todo cuenta.</summary>
    static bool[] MascaraPlantaAlta(Vector3[] v, int[] idx, int n, bool[] usar, int w, int h, float minX, float minZ, float ppm)
    {
        List<Bounds> cajas = CajasPlantaAlta();
        if (cajas.Count == 0) return null;
        var m = new bool[w * h];

        void Caja(float x0, float z0, float x1, float z1)
        {
            int px0 = Mathf.Clamp(Mathf.FloorToInt((x0 - minX) * ppm), 0, w - 1);
            int px1 = Mathf.Clamp(Mathf.CeilToInt((x1 - minX) * ppm), 0, w - 1);
            int pz0 = Mathf.Clamp(Mathf.FloorToInt((z0 - minZ) * ppm), 0, h - 1);
            int pz1 = Mathf.Clamp(Mathf.CeilToInt((z1 - minZ) * ppm), 0, h - 1);
            for (int z = pz0; z <= pz1; z++)
                for (int x = px0; x <= px1; x++)
                    m[z * w + x] = true;
        }

        foreach (Bounds b in cajas)
            Caja(b.min.x, b.min.z, b.max.x, b.max.z);
        for (int t = 0; t < n; t++)
        {
            if (!usar[t]) continue;
            Vector3 c = (v[idx[t * 3]] + v[idx[t * 3 + 1]] + v[idx[t * 3 + 2]]) / 3f;
            if (c.y > 1.0f && c.y < AlturaPlantaAlta + 0.75f)
                Caja(c.x - 3f, c.z - 3f, c.x + 3f, c.z + 3f);
        }
        return m;
    }

    static float AreaPlanta(Vector3 a, Vector3 b, Vector3 c)
    {
        return Mathf.Abs((b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z)) * 0.5f;
    }

    static float Cruz(Vector2 u, Vector2 w) => u.x * w.y - u.y * w.x;

    /// <summary>Marca los píxeles que toca el triángulo (medio píxel de holgura en cada borde:
    /// así no quedan rendijas entre triángulos vecinos).</summary>
    static void Rasterizar(byte[] g, int w, int h, Vector2 a, Vector2 b, Vector2 c, byte valor, bool[] mascara = null)
    {
        int x0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - 1f), 0, w - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x)) + 1f), 0, w - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - 1f), 0, h - 1);
        int y1 = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y)) + 1f), 0, h - 1);

        float area = Cruz(b - a, c - a);
        if (Mathf.Abs(area) < 1e-5f)
        {
            Vector2 m = (a + b + c) / 3f;
            Marcar(g, w, h, (int)m.x, (int)m.y, valor, mascara);
            return;
        }
        float s = Mathf.Sign(area);
        float hab = (b - a).magnitude * 0.5f, hbc = (c - b).magnitude * 0.5f, hca = (a - c).magnitude * 0.5f;

        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                var q = new Vector2(x + 0.5f, y + 0.5f);
                if (s * Cruz(b - a, q - a) >= -hab && s * Cruz(c - b, q - b) >= -hbc && s * Cruz(a - c, q - c) >= -hca)
                    Marcar(g, w, h, x, y, valor, mascara);
            }
        }
    }

    static void Marcar(byte[] g, int w, int h, int x, int y, byte valor, bool[] mascara)
    {
        if (x < 0 || y < 0 || x >= w || y >= h) return;
        int i = y * w + x;
        if (mascara != null && !mascara[i]) return;
        if (valor == 2 || g[i] == 0) g[i] = valor;
    }

    /// <summary>Junta los triángulos de escalera que se tocan (celdas de 3 m) y deja el centro
    /// de cada escalera.</summary>
    static void AgruparEscaleras(List<(Vector3 centro, float area)> escalones, List<Vector3> salida)
    {
        const float Celda = 3f;
        var grupos = new Dictionary<Vector2Int, int>();
        var suma = new List<Vector3>();
        var area = new List<float>();
        var padre = new List<int>();

        int Raiz(int i) { while (padre[i] != i) { padre[i] = padre[padre[i]]; i = padre[i]; } return i; }

        foreach (var (centro, a) in escalones)
        {
            var celda = new Vector2Int(Mathf.FloorToInt(centro.x / Celda), Mathf.FloorToInt(centro.z / Celda));
            if (!grupos.TryGetValue(celda, out int g))
            {
                g = suma.Count;
                grupos[celda] = g;
                suma.Add(Vector3.zero);
                area.Add(0f);
                padre.Add(g);
            }
            suma[g] += centro * a;
            area[g] += a;
        }

        // une celdas vecinas
        foreach (var kv in grupos)
        {
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (grupos.TryGetValue(kv.Key + new Vector2Int(dx, dz), out int otro))
                    {
                        int ra = Raiz(kv.Value), rb = Raiz(otro);
                        if (ra != rb) padre[rb] = ra;
                    }
                }
        }

        var total = new Dictionary<int, (Vector3 s, float a)>();
        for (int i = 0; i < suma.Count; i++)
        {
            int r = Raiz(i);
            total.TryGetValue(r, out var t);
            total[r] = (t.s + suma[i], t.a + area[i]);
        }
        foreach (var t in total.Values)
            if (t.a > 1.5f)
                salida.Add(t.s / t.a);
    }

    static readonly Color32 Papel = new(236, 228, 208, 255);
    static readonly Color32 Tinta = new(38, 33, 30, 255);
    static readonly Color32 RayaA = new(190, 174, 148, 255);
    static readonly Color32 RayaB = new(228, 218, 196, 255);

    static Texture2D Pintar(byte[] g, int w, int h)
    {
        var px = new Color32[w * h];
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                byte c = g[i];
                if (c == 0)
                {
                    // fuera: tinta si toca algo caminable (la pared), si no transparente
                    px[i] = Vecino(g, w, h, x, y) ? Tinta : new Color32(0, 0, 0, 0);
                }
                else if (Borde(g, w, h, x, y))
                    px[i] = Tinta;
                else if (c == 2)
                    px[i] = ((x + y) / 3) % 2 == 0 ? RayaA : RayaB;
                else
                    px[i] = Papel;
            }
        }

        var t = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
            hideFlags = HideFlags.HideAndDontSave,
            name = "PlanoNivel",
        };
        t.SetPixels32(px);
        t.Apply(false, true);
        return t;
    }

    static bool Vecino(byte[] g, int w, int h, int x, int y)
    {
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int xx = x + dx, yy = y + dy;
                if (xx >= 0 && yy >= 0 && xx < w && yy < h && g[yy * w + xx] != 0) return true;
            }
        return false;
    }

    static bool Borde(byte[] g, int w, int h, int x, int y)
    {
        return (x == 0 || g[y * w + x - 1] == 0) || (x == w - 1 || g[y * w + x + 1] == 0)
            || (y == 0 || g[(y - 1) * w + x] == 0) || (y == h - 1 || g[(y + 1) * w + x] == 0);
    }
}
