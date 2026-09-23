using UnityEngine;

/// <summary>
/// Texturas de la interfaz del inventario, generadas por código: marco de los lugares,
/// panel, viñeta y el icono de la mano. Dev_SetupPropsUTEZ las guarda como PNG; si el
/// Player no las tiene asignadas, InventarioUI las genera al vuelo.
/// </summary>
public static class InventarioTexturas
{
    static readonly Color Borde = new Color(0.58f, 0.55f, 0.49f, 0.60f);
    static readonly Color Ambar = new Color(1.00f, 0.72f, 0.36f, 0.95f);
    static readonly Color Hueso = new Color(0.92f, 0.86f, 0.74f, 1f);

    /// <summary>Lugar de la barra/inventario: cuadro oscuro con esquinas redondas.</summary>
    public static Texture2D Lugar(int size, bool elegido)
    {
        var tex = Nueva(size, size, elegido ? "UI_LugarElegido" : "UI_Lugar");
        float radio = size * 0.14f;
        float grosor = elegido ? size * 0.035f : size * 0.018f;
        Color borde = elegido ? Ambar : Borde;
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = CajaRedonda(x + 0.5f, y + 0.5f, size * 0.5f, size * 0.5f,
                                      size * 0.5f - 2f, size * 0.5f - 2f, radio);
                float dentro = Mathf.Clamp01(0.5f - d);
                float v = (float)y / size;
                float mugre = Mathf.PerlinNoise(x * 0.09f, y * 0.09f);
                Color relleno = new Color(0.05f + 0.02f * v, 0.05f + 0.02f * v, 0.06f + 0.02f * v,
                                          0.72f + 0.06f * mugre);
                // sombra interior junto al borde
                float sombra = Mathf.Clamp01(1f + d / (size * 0.10f));
                relleno.r *= 1f - 0.35f * sombra;
                relleno.g *= 1f - 0.35f * sombra;
                relleno.b *= 1f - 0.35f * sombra;
                float linea = Mathf.Clamp01(grosor * 0.5f + 0.5f - Mathf.Abs(d + grosor * 0.5f));
                Color c = Color.Lerp(relleno, borde, linea * borde.a);
                c.a = Mathf.Max(relleno.a * dentro, linea * borde.a);
                if (elegido)
                {
                    float brillo = Mathf.Clamp01(1f - Mathf.Abs(d + grosor) / (size * 0.09f)) * 0.35f;
                    c = Color.Lerp(c, new Color(Ambar.r, Ambar.g, Ambar.b, c.a), brillo);
                }
                px[y * size + x] = c;
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    /// <summary>Panel del inventario: lamina oscura con manchas, marco gastado y remaches.</summary>
    public static Texture2D Panel(int size)
    {
        var tex = Nueva(size, size, "UI_Panel");
        var px = new Color[size * size];
        float radio = size * 0.04f;
        float marco = size * 0.012f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = CajaRedonda(x + 0.5f, y + 0.5f, size * 0.5f, size * 0.5f,
                                      size * 0.5f - 1f, size * 0.5f - 1f, radio);
                float dentro = Mathf.Clamp01(0.5f - d);
                float n1 = Mathf.PerlinNoise(x * 0.02f + 3.1f, y * 0.02f + 7.7f);
                float n2 = Mathf.PerlinNoise(x * 0.11f, y * 0.11f);
                Color c = new Color(0.035f + 0.02f * n1, 0.036f + 0.018f * n1, 0.040f + 0.015f * n1, 0.90f);
                c = Color.Lerp(c, new Color(0.10f, 0.07f, 0.04f, 0.9f), Mathf.Clamp01((n1 - 0.62f) * 3f) * 0.6f);
                c.r += (n2 - 0.5f) * 0.012f;
                float borde = Mathf.Clamp01(marco + 0.5f - Mathf.Abs(d + marco));
                Color metal = new Color(0.30f + 0.08f * n2, 0.28f + 0.07f * n2, 0.25f + 0.05f * n2, 1f);
                c = Color.Lerp(c, metal, borde);
                c.a = Mathf.Max(0.90f * dentro, borde);
                px[y * size + x] = c;
            }
        }
        // remaches en las esquinas
        float m = size * 0.045f;
        foreach (var p in new[] { new Vector2(m, m), new Vector2(size - m, m), new Vector2(m, size - m),
                                  new Vector2(size - m, size - m) })
        {
            for (int y = (int)(p.y - 6); y <= p.y + 6; y++)
            {
                for (int x = (int)(p.x - 6); x <= p.x + 6; x++)
                {
                    if (x < 0 || y < 0 || x >= size || y >= size) continue;
                    float r = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), p);
                    float k = Mathf.Clamp01(size * 0.008f + 0.5f - r);
                    if (k <= 0f) continue;
                    float luz = Mathf.Clamp01(0.6f - (x - p.x + y - p.y) * 0.05f);
                    Color rem = new Color(0.34f + 0.2f * luz, 0.32f + 0.18f * luz, 0.28f + 0.15f * luz, 1f);
                    px[y * size + x] = Color.Lerp(px[y * size + x], rem, k);
                }
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    /// <summary>Oscurece las orillas de la pantalla con el inventario abierto.</summary>
    public static Texture2D Vineta(int size)
    {
        var tex = Nueva(size, size, "UI_Vineta");
        var px = new Color[size * size];
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f;
                float v = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(u * u + v * v) / Mathf.Sqrt(2f);
                float a = Mathf.SmoothStep(0f, 0.75f, (r - 0.35f) / 0.65f);
                px[y * size + x] = new Color(0f, 0f, 0f, a);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    /// <summary>Icono del lugar 1 (manos libres): contorno de una mano abierta.</summary>
    public static Texture2D Mano(int size)
    {
        var tex = Nueva(size, size, "UI_Mano");
        var px = new Color[size * size];
        float aa = 1.5f / size;
        float grosor = 0.013f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size;
                float v = (y + 0.5f) / size;
                float d = SdfMano(u, v);
                float linea = Mathf.Clamp01((grosor + aa - Mathf.Abs(d)) / (2f * aa));
                float relleno = d < 0f ? 0.10f : 0f;
                float a = Mathf.Max(linea, relleno);
                px[y * size + x] = new Color(1f, 1f, 1f, a);      // blanco, como los iconos de la referencia
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    /// <summary>Icono de línea blanca (como el de la mano), para lo que se ve mejor dibujado que
    /// en foto: la linterna de la barra rápida, en diagonal como en la referencia.</summary>
    public static Texture2D Linterna(int size)
    {
        var tex = Nueva(size, size, "UI_Linterna");
        var px = new Color[size * size];
        float aa = 1.5f / size;
        float grosor = 0.016f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // girado 45 grados: la cabeza arriba a la derecha
                float u0 = (x + 0.5f) / size - 0.5f, v0 = (y + 0.5f) / size - 0.5f;
                float u = (u0 + v0) * 0.7071f + 0.5f, v = (v0 - u0) * 0.7071f + 0.5f;
                float d = SdfLinterna(u, v);
                float linea = Mathf.Clamp01((grosor + aa - Mathf.Abs(d)) / (2f * aa));
                px[y * size + x] = new Color(1f, 1f, 1f, linea);
            }
        }
        tex.SetPixels(px);
        tex.Apply();
        return tex;
    }

    static float SdfLinterna(float u, float v)
    {
        float d = CajaRedonda(u, v, 0.40f, 0.50f, 0.22f, 0.075f, 0.03f);          // cuerpo
        d = Mathf.Min(d, CajaRedonda(u, v, 0.72f, 0.50f, 0.10f, 0.115f, 0.03f));  // cabeza
        d = Mathf.Min(d, CajaRedonda(u, v, 0.40f, 0.60f, 0.05f, 0.025f, 0.01f));  // botón
        return d;
    }

    static float SdfMano(float u, float v)
    {
        float d = CajaRedonda(u, v, 0.50f, 0.36f, 0.19f, 0.17f, 0.10f);           // palma
        d = Mathf.Min(d, CajaRedonda(u, v, 0.50f, 0.13f, 0.13f, 0.10f, 0.05f));    // muñeca
        d = Mathf.Min(d, Capsula(u, v, 0.375f, 0.50f, 0.345f, 0.83f, 0.045f));     // indice
        d = Mathf.Min(d, Capsula(u, v, 0.470f, 0.52f, 0.470f, 0.885f, 0.045f));    // medio
        d = Mathf.Min(d, Capsula(u, v, 0.565f, 0.51f, 0.595f, 0.845f, 0.044f));    // anular
        d = Mathf.Min(d, Capsula(u, v, 0.650f, 0.47f, 0.715f, 0.735f, 0.040f));    // menique
        d = Mathf.Min(d, Capsula(u, v, 0.330f, 0.30f, 0.170f, 0.53f, 0.050f));     // pulgar
        return d;
    }

    static float Capsula(float px, float py, float ax, float ay, float bx, float by, float r)
    {
        float pax = px - ax, pay = py - ay, bax = bx - ax, bay = by - ay;
        float h = Mathf.Clamp01((pax * bax + pay * bay) / (bax * bax + bay * bay));
        float dx = pax - bax * h, dy = pay - bay * h;
        return Mathf.Sqrt(dx * dx + dy * dy) - r;
    }

    static float CajaRedonda(float px, float py, float cx, float cy, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(px - cx) - hx + r;
        float qy = Mathf.Abs(py - cy) - hy + r;
        float fuera = new Vector2(Mathf.Max(qx, 0f), Mathf.Max(qy, 0f)).magnitude;
        return fuera + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
    }

    static Texture2D Nueva(int w, int h, string nombre)
    {
        return new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            name = nombre,
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear,
        };
    }
}
