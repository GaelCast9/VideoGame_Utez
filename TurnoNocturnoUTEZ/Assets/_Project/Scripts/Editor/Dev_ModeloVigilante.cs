using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

/// <summary>Construye la figura encapuchada de Docencia 3 en el sistema modular de Unity.</summary>
internal static class Dev_ModeloVigilante
{
    const string Carpeta = "Assets/_Project/Art/Materials/Docencia3";
    const string RutaAbrigo = "Assets/_Project/Art/Models/SM_Vigilante_Abrigo.asset";

    internal static Transform Crear(Transform raiz)
    {
        if (!AssetDatabase.IsValidFolder(Carpeta))
            AssetDatabase.CreateFolder("Assets/_Project/Art/Materials", "Docencia3");

        Material abrigo = MaterialDe("Abrigo", new Color(0.065f, 0.077f, 0.088f), 0.12f);
        Material mascara = MaterialDe("Porcelana", new Color(0.68f, 0.58f, 0.45f), 0.25f);
        Material hueco = MaterialDe("Huecos", new Color(0.015f, 0.012f, 0.014f), 0.06f);
        var figura = new GameObject("Vigilante_Enmascarado").transform;
        figura.SetParent(raiz, false);

        // El abrigo oculta el cuerpo y forma una silueta estrecha con hombros caídos.
        var manto = new GameObject("Abrigo rasgado", typeof(MeshFilter), typeof(MeshRenderer));
        manto.transform.SetParent(figura, false);
        manto.GetComponent<MeshFilter>().sharedMesh = MallaAbrigo();
        manto.GetComponent<MeshRenderer>().sharedMaterial = abrigo;
        Segmento(figura, "Pierna izquierda", new Vector3(-0.12f, 1.17f, 0), new Vector3(-0.21f, 0.14f, 0), 0.19f, abrigo);
        Segmento(figura, "Pierna derecha", new Vector3(0.12f, 1.17f, 0), new Vector3(0.12f, 0.14f, -0.16f), 0.18f, abrigo);
        Forma(figura, "Bota izquierda", new Vector3(-0.21f, 0.11f, 0.10f), new Vector3(0.19f, 0.20f, 0.36f), hueco);
        Forma(figura, "Bota derecha", new Vector3(0.12f, 0.11f, -0.06f), new Vector3(0.18f, 0.20f, 0.35f), hueco);

        Brazo(figura, -1, new Vector3(-0.43f, 1.25f, 0.04f), new Vector3(-0.38f, 0.82f, 0.27f), abrigo, mascara);
        Brazo(figura, 1, new Vector3(0.44f, 1.34f, 0.21f), new Vector3(0.30f, 1.02f, 0.50f), abrigo, mascara);

        var cabeza = new GameObject("Cabeza ladeada").transform;
        cabeza.SetParent(figura, false);
        cabeza.localPosition = new Vector3(0.06f, 2.11f, 0.09f);
        cabeza.localRotation = Quaternion.Euler(12f, -7f, -16f);
        Forma(cabeza, "Capucha", Vector3.zero, new Vector3(0.45f, 0.59f, 0.45f), abrigo);
        Forma(cabeza, "Máscara", new Vector3(0, -0.025f, 0.20f), new Vector3(0.31f, 0.45f, 0.15f), mascara);
        var ojo = Forma(cabeza, "Órbita izquierda", new Vector3(-0.074f, 0.018f, 0.277f), new Vector3(0.098f, 0.041f, 0.02f), hueco);
        ojo.localRotation = Quaternion.Euler(0, -14f, -16f);
        ojo = Forma(cabeza, "Órbita derecha", new Vector3(0.069f, 0.031f, 0.278f), new Vector3(0.087f, 0.040f, 0.02f), hueco);
        ojo.localRotation = Quaternion.Euler(0, 14f, 14f);
        Forma(cabeza, "Corte de la boca", new Vector3(0.014f, -0.105f, 0.276f), new Vector3(0.024f, 0.106f, 0.018f), hueco);
        return figura;
    }

    static Mesh MallaAbrigo()
    {
        Mesh guardada = AssetDatabase.LoadAssetAtPath<Mesh>(RutaAbrigo);
        if (guardada != null)
            return guardada;

        const int lados = 24;
        float[] altura = { 2.00f, 1.90f, 1.66f, 1.27f, 0.83f, 0.48f };
        float[] radioX = { 0.15f, 0.31f, 0.28f, 0.25f, 0.35f, 0.42f };
        float[] radioZ = { 0.12f, 0.19f, 0.22f, 0.21f, 0.24f, 0.27f };
        var vertices = new Vector3[lados * altura.Length];
        var indices = new int[lados * (altura.Length - 1) * 6];

        for (int fila = 0; fila < altura.Length; fila++)
        {
            for (int lado = 0; lado < lados; lado++)
            {
                float angulo = 2f * Mathf.PI * lado / lados;
                float pliegue = 1f + 0.11f * Mathf.Sin(7f * angulo + fila * 0.27f);
                float bajo = fila == altura.Length - 1
                    ? 0.20f * Mathf.Cos(angulo) + 0.13f * Mathf.Sin(9f * angulo)
                    : 0f;
                int v = fila * lados + lado;
                vertices[v] = new Vector3(Mathf.Sin(angulo) * radioX[fila] * pliegue,
                    altura[fila] + bajo, Mathf.Cos(angulo) * radioZ[fila] * pliegue - fila * 0.025f);
                if (fila == altura.Length - 1)
                    continue;

                int siguiente = fila * lados + (lado + 1) % lados;
                int i = v * 6;
                indices[i] = v;
                indices[i + 1] = v + lados;
                indices[i + 2] = siguiente;
                indices[i + 3] = siguiente;
                indices[i + 4] = v + lados;
                indices[i + 5] = siguiente + lados;
            }
        }

        var malla = new Mesh { name = "SM_Vigilante_Abrigo", vertices = vertices, triangles = indices };
        malla.RecalculateNormals();
        malla.RecalculateBounds();
        AssetDatabase.CreateAsset(malla, RutaAbrigo);
        return malla;
    }

    static void Brazo(Transform figura, int lado, Vector3 codo, Vector3 mano, Material tela, Material piel)
    {
        Segmento(figura, "Manga", new Vector3(lado * 0.21f, 1.91f, 0), codo, 0.22f, tela);
        Segmento(figura, "Antebrazo", codo, mano, 0.15f, tela);
        Forma(figura, "Palma", mano, new Vector3(0.15f, 0.20f, 0.09f), piel);
        for (int i = 0; i < 4; i++)
        {
            var baseDedo = mano + new Vector3((i - 1.5f) * 0.034f, -0.064f, 0.017f);
            var punta = baseDedo + new Vector3((i - 1.5f) * 0.023f, -0.14f + Mathf.Abs(i - 1.5f) * 0.023f, 0.067f);
            Segmento(figura, "Dedo", baseDedo, punta, 0.03f, piel);
        }
    }

    static void Segmento(Transform padre, string nombre, Vector3 desde, Vector3 hasta, float ancho, Material material)
    {
        Vector3 eje = hasta - desde;
        Transform pieza = Forma(padre, nombre, (desde + hasta) * 0.5f,
            new Vector3(ancho, eje.magnitude + ancho * 0.5f, ancho), material);
        pieza.localRotation = Quaternion.FromToRotation(Vector3.up, eje);
    }

    static Transform Forma(Transform padre, string nombre, Vector3 posicion, Vector3 escala, Material material)
    {
        GameObject pieza = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        pieza.name = nombre;
        pieza.transform.SetParent(padre, false);
        pieza.transform.localPosition = posicion;
        pieza.transform.localScale = escala;
        Object.DestroyImmediate(pieza.GetComponent<Collider>());
        var renderer = pieza.GetComponent<Renderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.On;
        return pieza.transform;
    }

    static Material MaterialDe(string nombre, Color color, float rugosidad)
    {
        string ruta = $"{Carpeta}/Mat_Vigilante_{nombre}.mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material != null)
            return material;

        material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", rugosidad);
        AssetDatabase.CreateAsset(material, ruta);
        return material;
    }
}
