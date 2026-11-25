#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Ajusta automaticamente los importers de los kits horneados de la UTEZ
/// (pasillo de Docencia 4, aulas y objetos del juego). Solo actua sobre esas
/// carpetas concretas: el resto del proyecto no se toca.
/// </summary>
public class Dev_PasilloUTEZ_Importer : AssetPostprocessor
{
    public const string TexRoot   = "Assets/_Project/Art/Textures/PasilloUTEZ/";
    public const string ModelRoot = "Assets/_Project/Art/Models/PasilloUTEZ/";
    public const string TexRootAulas   = "Assets/_Project/Art/Textures/AulasUTEZ/";
    public const string ModelRootAulas = "Assets/_Project/Art/Models/AulasUTEZ/";
    public const string TexRootProps   = "Assets/_Project/Art/Textures/Props/";
    public const string ModelRootProps = "Assets/_Project/Art/Models/Props/";
    // criaturas y personajes con armadura (Blender: props/11_monstruo.py y siguientes)
    public const string TexRootPersonajes   = "Assets/_Project/Art/Textures/Personajes/";
    public const string ModelRootPersonajes = "Assets/_Project/Art/Models/Personajes/";
    // la basura del tema de terror (Blender: terror/basura.py); se importa como los objetos
    // (solo esa subcarpeta: las texturas del deterioro, en Terror/Textures, son datos y las
    // ajusta Dev_TemaTerror)
    public const string TexRootBasura   = "Assets/_Project/Art/Terror/Textures/Basura/";
    public const string ModelRootBasura = "Assets/_Project/Art/Terror/Models/Basura/";

    // el exterior de Docencia 4 (nivel 3; Blender: exterior/03_exportar_unity.py): sus texturas
    // son mosaicos que se repiten por metro, no atlas
    public const string TexRootExterior   = "Assets/_Project/Art/Textures/ExteriorUTEZ/";
    public const string ModelRootExterior = "Assets/_Project/Art/Models/ExteriorUTEZ/";
    public const string TexRootPoolrooms   = "Assets/_Project/Art/Textures/PoolroomsUTEZ/";
    public const string ModelRootPoolrooms = "Assets/_Project/Art/Models/PoolroomsUTEZ/";

    static bool EsTextura(string p) => p.StartsWith(TexRoot) || p.StartsWith(TexRootAulas) || p.StartsWith(TexRootProps)
                                       || p.StartsWith(TexRootPersonajes) || p.StartsWith(TexRootBasura)
                                       || p.StartsWith(TexRootExterior) || p.StartsWith(TexRootPoolrooms);
    static bool EsModelo(string p)  => p.StartsWith(ModelRoot) || p.StartsWith(ModelRootAulas) || p.StartsWith(ModelRootProps)
                                       || p.StartsWith(ModelRootPersonajes) || p.StartsWith(ModelRootBasura)
                                       || p.StartsWith(ModelRootExterior) || p.StartsWith(ModelRootPoolrooms);

    void OnPreprocessTexture()
    {
        if (!EsTextura(assetPath)) return;

        var ti = (TextureImporter)assetImporter;
        string n = Path.GetFileNameWithoutExtension(assetPath);

        ti.mipmapEnabled = true;
        ti.wrapMode = TextureWrapMode.Clamp;   // son atlas: Clamp evita sangrado entre islas
        ti.filterMode = FilterMode.Bilinear;
        // Streaming de mipmaps (2026-09-23): con 70 texturas de 2048 residentes el proyecto
        // pedía ~600 MB de VRAM y se notaba en los tirones. Así solo se carga el nivel que
        // se ve desde donde está la cámara. Ver Dev_Optimizacion.
        ti.streamingMipmaps = true;
        ti.streamingMipmapsPriority = 0;

        if (n.EndsWith("_Normal"))
        {
            ti.textureType = TextureImporterType.NormalMap;
            ti.sRGBTexture = false;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
        else if (n.EndsWith("_MetallicSmoothness"))
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = false;
            ti.alphaSource = TextureImporterAlphaSource.FromInput;  // A = smoothness
            ti.alphaIsTransparency = false;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
        }
        else if (n.EndsWith("_Occlusion") || n.EndsWith("_Opacity"))
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = false;
        }
        else // _BaseColor, _Emission
        {
            ti.textureType = TextureImporterType.Default;
            ti.sRGBTexture = true;
        }

        if (assetPath.StartsWith(TexRootExterior) || assetPath.StartsWith(TexRootPoolrooms))
        {
            ti.wrapMode = TextureWrapMode.Repeat;     // mosaico de S metros: se repite sin costura
            ti.maxTextureSize = 1024;
            ti.anisoLevel = 8;                        // pisos vistos de canto (andador, estacionamiento)
        }
    }

    void OnPreprocessModel()
    {
        if (!EsModelo(assetPath)) return;

        var mi = (ModelImporter)assetImporter;
        mi.useFileScale = true;
        mi.globalScale = 1f;
        // El FBX de Blender guarda los vertices en coordenadas de Blender y pone la rotacion
        // correctora en el root. Se deja asi (no se hornea) y el prefab la anida bajo un root
        // propio, para que el builder pueda rotar la pieza sin acostarla.
        mi.bakeAxisConversion = false;

        mi.importCameras = false;
        mi.importLights = false;
        mi.importVisibility = false;
        mi.importAnimation = false;
        mi.animationType = ModelImporterAnimationType.None;

        // los materiales los crea Dev_SetupPasilloUTEZ desde las texturas horneadas
        mi.materialImportMode = ModelImporterMaterialImportMode.None;

        mi.importNormals = ModelImporterNormals.Import;
        // El pasillo trae tangentes del FBX. Varias piezas de aula tienen n-gons
        // (tapas de cilindro) y Blender no les exporta tangentes: ahi las calcula Unity.
        mi.importTangents = assetPath.StartsWith(ModelRoot)
            ? ModelImporterTangents.Import
            : ModelImporterTangents.CalculateMikk;
        // UV2 para lightmaps, salvo en los objetos del juego: miden centimetros y el FBX los
        // trae a escala 1/100, y el desenvuelto de Unity dejaba la llave sin un solo triangulo.
        // Su UV de horneado ya no se encima, asi que sirve igual si algun dia se hornea luz.
        mi.generateSecondaryUV = !assetPath.StartsWith(ModelRootProps) && !assetPath.StartsWith(ModelRootBasura) && !assetPath.StartsWith(ModelRootPoolrooms);
        mi.meshCompression = ModelImporterMeshCompression.Off;
        mi.isReadable = false;
        mi.addCollider = false;                             // los colliders se ponen en el prefab

        if (assetPath.StartsWith(ModelRootPersonajes))
        {
            // traen armadura: rig genérico y SIN optimizar, porque los huesos los mueve
            // CriaturaProcedural (IK de patas, cabeza, cola) y tienen que existir como Transform
            mi.animationType = ModelImporterAnimationType.Generic;
            mi.optimizeGameObjects = false;
            mi.importAnimation = false;
            mi.generateSecondaryUV = false;
            mi.importTangents = ModelImporterTangents.CalculateMikk;
            mi.skinWeights = ModelImporterSkinWeights.Custom;
            mi.maxBonesPerVertex = 4;
        }

        if (assetPath.StartsWith(ModelRootExterior))
        {
            // 300 piezas con varios materiales cada una: los materiales llegan por nombre y
            // Dev_Nivel3Exterior los reasigna (AddRemap) a los URP de Materials/ExteriorUTEZ
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            mi.generateSecondaryUV = false;           // terreno de 100 m y sin luz horneada
            mi.importTangents = ModelImporterTangents.CalculateMikk;
        }
    }
}
#endif
