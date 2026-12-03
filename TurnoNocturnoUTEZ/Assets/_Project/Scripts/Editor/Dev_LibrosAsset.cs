#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Genera el asset de libros del campus (2026-12-03). Los estantes del kit
/// (<c>AulasUTEZ/Estante.prefab</c>) son una rejilla abierta de cuatro postes y cuatro tablas, y
/// hasta ahora se veían vacíos en la Biblioteca y en las aulas.
///
/// Lo que deja en el proyecto:
/// <list type="bullet">
///   <item><b>Una hilera</b> (<c>Props/Libros_Hilera.prefab</c>): 1.00 × 0.30 × 0.20 m de libros de
///     pie con el lomo hacia +z, para poner a mano sobre cualquier tabla.</item>
///   <item><b>Una rejilla</b> (<c>Props/Libros_Rejilla.prefab</c>): las cuatro hileras de UNA cara
///     de un Estante de <see cref="AltoEstante"/> m de alto (el de la Biblioteca), en una sola
///     malla y con un solo collider.</item>
///   <item><b>4 variantes</b> de cada una (A–D), para que 400 caras de estante no se vean
///     calcadas: cambian los anchos, las alturas, los huecos, los libros inclinados y los montones
///     tumbados. La D va medio vacía.</item>
/// </list>
///
/// <b>Un solo material y una sola llamada de dibujo por objeto.</b> El color de cada libro no va en
/// un material propio (eso serían 12 materiales y 12 llamadas por estante): va en las UV. La
/// textura <c>Tex_Prop_Libros.png</c> son 12 columnas de color con las tapas arriba y el papel
/// abajo, y cada cara del libro apunta a la mitad que le toca. Filtro Point y sin mipmaps para que
/// no se mezclen las columnas.
///
/// <b>Los libros no tiran sombra</b> (<see cref="UnityEngine.Rendering.ShadowCastingMode.Off"/>):
/// la Biblioteca solo tiene 4 luces con sombra y el atlas no da para más.
///
/// <b>Sí tienen collider,</b> y eso es gameplay, no decoración: el Estante abierto deja pasar un
/// rayo entre tabla y tabla, así que las hileras eran un refugio a medias. Un estante lleno corta
/// la línea de vista del <see cref="Velador"/> de verdad.
///
/// Quien los coloca en la Biblioteca es <c>Dev_SetupBiblioteca.LlenarEstantes</c>.
/// </summary>
public static class Dev_LibrosAsset
{
    const string DirTex = "Assets/_Project/Art/Textures/Props";
    const string DirMat = "Assets/_Project/Art/Materials/Props";
    const string DirMalla = "Assets/_Project/Art/Models/Libros";
    const string DirPrefab = "Assets/_Project/Art/Prefabs/Props";

    const string RutaTex = DirTex + "/Tex_Prop_Libros.png";
    const string RutaMat = DirMat + "/Mat_Prop_Libros.mat";

    public const string PrefabHilera = DirPrefab + "/Libros_Hilera.prefab";
    public const string PrefabRejilla = DirPrefab + "/Libros_Rejilla.prefab";
    public const int Variantes = 4;

    /// <summary>Cuánto mide la hilera suelta, en metros: 1 m de largo (x), 0.20 de fondo (z).</summary>
    const float LargoHilera = 1f;
    const float FondoHilera = 0.20f;

    /// <summary>
    /// El alto del Estante al que le queda la rejilla: el de la Biblioteca (el prefab mide 1.80 y
    /// ahí se estira a 1.95). Para otro alto, pon hileras sueltas a mano.
    /// </summary>
    public const float AltoEstante = 1.95f;

    /// <summary>
    /// Dónde quedan las cuatro tablas del <c>Estante.prefab</c>, como fracción de su alto. Salen de
    /// medir la malla: tablas de 2.2 cm con la cara de arriba en y = 0.151, 0.631, 1.111 y 1.591 de
    /// un prefab de 1.80. Si alguien cambia el modelo del estante, hay que volver a medirlas.
    /// </summary>
    public static readonly float[] Tablas = { 0.151f / 1.8f, 0.631f / 1.8f, 1.111f / 1.8f, 1.591f / 1.8f };

    /// <summary>Lo que queda libre encima de cada tabla, también como fracción del alto.</summary>
    static readonly float[] Hueco = { 0.48f / 1.8f, 0.48f / 1.8f, 0.48f / 1.8f, 0.209f / 1.8f };

    // 12 colores de tapa, apagados a propósito: el nivel va con el grade a −0.45 EV y los colores
    // saturados se ven de plástico.
    static readonly Color[] Tapas =
    {
        new(0.42f, 0.13f, 0.12f), new(0.16f, 0.24f, 0.18f), new(0.13f, 0.18f, 0.31f),
        new(0.49f, 0.36f, 0.16f), new(0.28f, 0.20f, 0.14f), new(0.33f, 0.33f, 0.31f),
        new(0.20f, 0.29f, 0.30f), new(0.38f, 0.22f, 0.26f), new(0.25f, 0.14f, 0.10f),
        new(0.45f, 0.42f, 0.33f), new(0.17f, 0.17f, 0.21f), new(0.35f, 0.28f, 0.20f),
    };

    const int AnchoColumna = 8;   // px por color; de sobra para que Point no se equivoque
    const int AltoTextura = 16;

    [MenuItem("Tools/TurnoNocturno/Props/1 - Generar el asset de libros", priority = 0)]
    public static void Generar()
    {
        AsegurarCarpeta(DirTex);
        AsegurarCarpeta(DirMat);
        AsegurarCarpeta(DirMalla);
        AsegurarCarpeta(DirPrefab);

        Texture2D tex = CrearTextura();
        Material mat = CrearMaterial(tex);

        var hileras = new Mesh[Variantes];
        var rejillas = new Mesh[Variantes];
        int libros = 0;
        for (int v = 0; v < Variantes; v++)
        {
            hileras[v] = GuardarMalla(TejerHilera(1000 + v, LargoHilera, 0.30f, v == 3 ? 0.55f : 0.9f),
                $"{DirMalla}/Mesh_Libros_Hilera_{(char)('A' + v)}.asset");
            rejillas[v] = GuardarMalla(TejerRejilla(2000 + v, v == 3 ? 0.55f : 0.9f),
                $"{DirMalla}/Mesh_Libros_Rejilla_{(char)('A' + v)}.asset");
            libros += (hileras[v].vertexCount + rejillas[v].vertexCount) / 20;   // 5 caras por libro
        }

        CrearPrefab(PrefabHilera, "Libros_Hilera", hileras[0], mat,
            new Vector3(0f, 0.15f, 0f), new Vector3(LargoHilera, 0.30f, FondoHilera));
        CrearPrefab(PrefabRejilla, "Libros_Rejilla", rejillas[0], mat,
            new Vector3(0f, AltoEstante * 0.5f, 0f), new Vector3(LargoHilera, AltoEstante, FondoHilera));

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();

        int trisRejilla = rejillas[0].triangles.Length / 3;
        Debug.Log($"[Libros] Asset generado:\n" +
                  $"  · {RutaTex} — 12 columnas de tapa + el papel, Point y sin mipmaps\n" +
                  $"  · {RutaMat} — un material para todos los libros\n" +
                  $"  · {Variantes} mallas de hilera y {Variantes} de rejilla en {DirMalla}\n" +
                  $"  · {PrefabHilera} y {PrefabRejilla}\n" +
                  $"  · {libros} libros tejidos; la rejilla A son {trisRejilla} triángulos por cara de estante\n" +
                  "  · SIGUIENTE para la Biblioteca: Tools → TurnoNocturno → Biblioteca → 1");
    }

    // ---------------------------------------------------------------- la textura
    static Texture2D CrearTextura()
    {
        int ancho = Tapas.Length * AnchoColumna;
        var tex = new Texture2D(ancho, AltoTextura, TextureFormat.RGBA32, mipChain: false, linear: false);
        for (int i = 0; i < Tapas.Length; i++)
        {
            // el papel va un poco distinto en cada columna: amarillea sin que se note la repetición
            var papel = new Color(0.78f, 0.73f, 0.62f) * (0.88f + 0.035f * (i % 4));
            papel.a = 1f;
            for (int x = i * AnchoColumna; x < (i + 1) * AnchoColumna; x++)
            for (int y = 0; y < AltoTextura; y++)
                tex.SetPixel(x, y, y >= AltoTextura / 2 ? Tapas[i] : papel);
        }
        tex.Apply();

        File.WriteAllBytes(RutaTex, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(RutaTex, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

        var imp = (TextureImporter)AssetImporter.GetAtPath(RutaTex);
        if (imp != null)
        {
            imp.textureType = TextureImporterType.Default;
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 128;
            imp.sRGBTexture = true;
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(RutaTex);
    }

    static Material CrearMaterial(Texture2D tex)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(RutaMat);
        if (m == null)
        {
            Shader sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            m = new Material(sh);
            AssetDatabase.CreateAsset(m, RutaMat);
        }
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        m.mainTexture = tex;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.12f);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", 0.12f);
        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    // ---------------------------------------------------------------- las mallas
    /// <summary>
    /// Una hilera de libros de pie a lo largo de x, con el lomo hacia +z y la base en y = 0. El
    /// pivote queda en el centro de la huella, sobre la tabla.
    /// </summary>
    static Mesh TejerHilera(int semilla, float largo, float altoMax, float densidad)
    {
        var t = new Telar();
        Hilera(t, semilla, largo, altoMax, densidad, 0f);
        return t.Malla("Libros_Hilera");
    }

    /// <summary>Las cuatro hileras de una cara del Estante, en una sola malla.</summary>
    static Mesh TejerRejilla(int semilla, float densidad)
    {
        var t = new Telar();
        for (int i = 0; i < Tablas.Length; i++)
        {
            float y = Tablas[i] * AltoEstante;
            // los libros nunca sobresalen del hueco: la tabla de arriba (o el final de los postes)
            float altoMax = Mathf.Min(0.32f, Hueco[i] * AltoEstante - 0.025f);
            Hilera(t, semilla + i * 37, LargoHilera, altoMax, densidad, y);
        }
        return t.Malla("Libros_Rejilla");
    }

    static void Hilera(Telar t, int semilla, float largo, float altoMax, float densidad, float baseY)
    {
        var rnd = new System.Random(semilla);
        float Entre(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        float x = -largo * 0.5f;
        float fin = largo * 0.5f;
        int tope = 0;

        // un extremo vacío de vez en cuando: un estante lleno hasta el borde no se lo cree nadie
        if (rnd.NextDouble() > densidad) x += Entre(0.1f, 0.3f);

        while (x < fin - 0.03f && tope++ < 40)
        {
            double tirada = rnd.NextDouble();

            if (tirada > densidad)                      // hueco
            {
                x += Entre(0.04f, 0.13f);
                continue;
            }

            if (tirada > densidad - 0.08f && x < fin - 0.22f && altoMax > 0.16f)
            {                                           // un montón tumbado
                float anchoM = Entre(0.15f, 0.19f);
                float fondoM = Mathf.Min(FondoHilera - 0.01f, Entre(0.11f, 0.15f));
                int cuantos = rnd.Next(2, 4);
                float y = baseY;
                for (int i = 0; i < cuantos; i++)
                {
                    float grueso = Entre(0.028f, 0.042f);
                    t.Libro(new Vector3(x + anchoM * 0.5f, y, FondoHilera * 0.5f - fondoM * 0.5f),
                        new Vector3(anchoM - Entre(0f, 0.012f), grueso, fondoM), 0f, rnd.Next(Tapas.Length));
                    y += grueso;
                }
                x += anchoM + Entre(0.01f, 0.05f);
                continue;
            }

            float grosor = Entre(0.03f, 0.072f);
            float alto = Mathf.Min(altoMax, Entre(altoMax * 0.66f, altoMax));
            float fondo = Mathf.Min(FondoHilera, Entre(FondoHilera * 0.78f, FondoHilera));
            // los que se inclinan: siempre apoyados en el de al lado, nunca el primero
            float inclina = tirada < 0.07f && x > -largo * 0.45f ? Entre(8f, 15f) : 0f;

            t.Libro(new Vector3(x + grosor * 0.5f, baseY, FondoHilera * 0.5f - fondo * 0.5f),
                new Vector3(grosor, alto, fondo), inclina, rnd.Next(Tapas.Length));
            x += grosor + (inclina > 0f ? Entre(0.01f, 0.03f) : Entre(0.001f, 0.006f));
        }
    }

    /// <summary>
    /// El telar: va acumulando cajas con sus UV. Cada libro son 5 caras (la de abajo no se ve
    /// nunca, la tapa la toca la madera) = 10 triángulos y 20 vértices.
    /// </summary>
    class Telar
    {
        readonly List<Vector3> _v = new();
        readonly List<Vector2> _uv = new();
        readonly List<int> _t = new();

        public void Libro(Vector3 centroBase, Vector3 tam, float inclinaZ, int color)
        {
            // 0..3 abajo, 4..7 arriba, en el sistema del libro
            Vector3[] p =
            {
                new(-0.5f, 0f, -0.5f), new(0.5f, 0f, -0.5f), new(0.5f, 0f, 0.5f), new(-0.5f, 0f, 0.5f),
                new(-0.5f, 1f, -0.5f), new(0.5f, 1f, -0.5f), new(0.5f, 1f, 0.5f), new(-0.5f, 1f, 0.5f),
            };
            Quaternion giro = Quaternion.Euler(0f, 0f, inclinaZ);
            var m = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                Vector3 l = new(p[i].x * tam.x, p[i].y * tam.y, p[i].z * tam.z);
                m[i] = centroBase + giro * l;
            }

            float u = (color + 0.5f) / Tapas.Length;
            Vector2 tapa = new(u, 0.75f);
            Vector2 papel = new(u, 0.25f);

            // lomo (+z) y las dos tapas (±x) van de color; el corte (−z) y el canto de arriba, papel
            Cara(m[3], m[2], m[6], m[7], tapa);    // +z, el lomo
            Cara(m[1], m[0], m[4], m[5], papel);   // -z, el corte de las hojas
            Cara(m[2], m[1], m[5], m[6], tapa);    // +x
            Cara(m[0], m[3], m[7], m[4], tapa);    // -x
            Cara(m[7], m[6], m[5], m[4], papel);   // +y
        }

        void Cara(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 uv)
        {
            int i = _v.Count;
            _v.Add(a); _v.Add(b); _v.Add(c); _v.Add(d);
            for (int k = 0; k < 4; k++) _uv.Add(uv);
            // a→b→c→d van en sentido antihorario vistos desde fuera, y en Unity la normal de un
            // triángulo es cross(b−a, c−a): con este orden cada cara mira hacia afuera
            _t.Add(i); _t.Add(i + 1); _t.Add(i + 2);
            _t.Add(i); _t.Add(i + 2); _t.Add(i + 3);
        }

        public Mesh Malla(string nombre)
        {
            var m = new Mesh { name = nombre };
            m.SetVertices(_v);
            m.SetUVs(0, _uv);
            m.SetTriangles(_t, 0);
            m.RecalculateNormals();
            m.RecalculateBounds();
            m.UploadMeshData(markNoLongerReadable: false);
            return m;
        }
    }

    static Mesh GuardarMalla(Mesh nueva, string ruta)
    {
        var vieja = AssetDatabase.LoadAssetAtPath<Mesh>(ruta);
        if (vieja == null)
        {
            AssetDatabase.CreateAsset(nueva, ruta);
            return nueva;
        }
        // se reescribe la misma malla para no romper las referencias de los prefabs y las escenas
        vieja.Clear();
        vieja.name = nueva.name;
        vieja.SetVertices(new List<Vector3>(nueva.vertices));
        vieja.SetUVs(0, new List<Vector2>(nueva.uv));
        vieja.SetTriangles(nueva.triangles, 0);
        vieja.RecalculateNormals();
        vieja.RecalculateBounds();
        EditorUtility.SetDirty(vieja);
        Object.DestroyImmediate(nueva);
        return vieja;
    }

    // ---------------------------------------------------------------- los prefabs
    static void CrearPrefab(string ruta, string nombre, Mesh malla, Material mat,
        Vector3 centroCollider, Vector3 tamCollider)
    {
        var go = new GameObject(nombre);
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        var mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = true;

        var caja = go.AddComponent<BoxCollider>();
        caja.center = centroCollider;
        caja.size = tamCollider;

        PrefabUtility.SaveAsPrefabAsset(go, ruta);
        Object.DestroyImmediate(go);
    }

    /// <summary>La malla de la variante que toca, o null si falta el asset.</summary>
    public static Mesh Variante(bool rejilla, int indice)
    {
        char c = (char)('A' + Mathf.Abs(indice) % Variantes);
        return AssetDatabase.LoadAssetAtPath<Mesh>(
            $"{DirMalla}/Mesh_Libros_{(rejilla ? "Rejilla" : "Hilera")}_{c}.asset");
    }

    static void AsegurarCarpeta(string ruta)
    {
        if (AssetDatabase.IsValidFolder(ruta)) return;
        string padre = Path.GetDirectoryName(ruta).Replace('\\', '/');
        AsegurarCarpeta(padre);
        AssetDatabase.CreateFolder(padre, Path.GetFileName(ruta));
    }
}
#endif
