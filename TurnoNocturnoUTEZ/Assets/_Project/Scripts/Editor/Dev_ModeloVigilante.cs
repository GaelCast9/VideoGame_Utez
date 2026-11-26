using System.Linq;
using UnityEditor;
using UnityEngine;

internal static class Dev_ModeloVigilante
{
    const string Arte = "Assets/_Project/Art/";

    internal static Transform Crear(Transform raiz)
    {
        var figura = new GameObject("Vigilante_Enmascarado").transform;
        figura.SetParent(raiz, false);
        Montar(figura, "Gabardina", "Abrigo", 0.16f);
        Montar(figura, "Manos", "Manos", 0.24f);
        Montar(figura, "Cuero", "Huecos", 0.34f);
        Montar(figura, "Careta", "Porcelana", 0.30f);
        return figura;
    }

    static void Montar(Transform figura, string pieza, string acabado, float brillo)
    {
        string ruta = Arte + "Models/Docencia3/" + pieza + ".obj";
        Mesh malla = AssetDatabase.LoadAllAssetsAtPath(ruta).OfType<Mesh>().Single();
        string rutaMaterial = Arte + "Materials/Docencia3/Mat_Vigilante_" + acabado + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(rutaMaterial);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, rutaMaterial);
        }
        material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(
            Arte + "Textures/Docencia3/" + pieza + ".png"));
        material.SetColor("_BaseColor", Color.white);
        material.SetFloat("_Smoothness", brillo);
        EditorUtility.SetDirty(material);
        var parte = new GameObject(pieza, typeof(MeshFilter), typeof(MeshRenderer));
        parte.transform.SetParent(figura, false);
        parte.GetComponent<MeshFilter>().sharedMesh = malla;
        parte.GetComponent<MeshRenderer>().sharedMaterial = material;
    }
}
