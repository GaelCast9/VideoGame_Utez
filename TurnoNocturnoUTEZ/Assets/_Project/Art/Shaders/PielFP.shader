Shader "TurnoNocturno/PielFP"
{
    // Piel de las manos de primera persona (fase 7.3, ronda 5).
    // Con URP/Lit las manos se veían "de madera": la luz cortaba en seco en el borde de la
    // sombra y el tono era parejo. La piel deja pasar un poco de luz:
    //   · el difuso envuelve más allá del borde, y esa franja se tiñe de rojo (la sangre),
    //   · a trasluz (los dedos contra una luz) brilla rojiza,
    //   · un borde suave de vello y grasa con la luz del ambiente,
    //   · el rebote de la linterna (ReboteLinterna.cs): la pared iluminada le da de frente a
    //     las manos. Es una luz que SOLO ven las manos: si fuera una luz de la escena haría un
    //     manchón en la pared.
    // Las propiedades son las de URP/Lit (_BaseMap, _BumpMap, _MetallicGlossMap...), así el
    // material se pasa de un shader al otro sin perder las texturas.
    Properties
    {
        [MainTexture] _BaseMap ("Color", 2D) = "white" {}
        [MainColor] _BaseColor ("Tinte", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Fuerza del normal", Float) = 1.0
        _MetallicGlossMap ("Metal (R) y suavidad (A)", 2D) = "white" {}
        _Smoothness ("Suavidad", Range(0, 1)) = 0.5
        _Metallic ("Metal (sin mapa)", Range(0, 1)) = 0.0

        _Envoltura ("Luz que pasa el borde de la sombra", Range(0, 1)) = 0.4
        // (el color se escribe en sRGB: Unity lo pasa a lineal; este queda en ~(0.9, 0.38, 0.25).
        //  Escrito como lineal, salía un rojo saturado y las manos parecían encendidas)
        _Sangre ("Color bajo la piel", Color) = (0.95, 0.65, 0.54, 1)
        _Trasluz ("A trasluz", Range(0, 1)) = 0.3
        _Borde ("Borde (vello y grasa)", Range(0, 1)) = 0.2

        // las demás que lee LitInput.hlsl
        [HideInInspector] _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _SpecColor ("Specular", Color) = (0.2, 0.2, 0.2)
        [HideInInspector] _EmissionColor ("Emission", Color) = (0, 0, 0)
        [HideInInspector] _Parallax ("Parallax", Range(0.005, 0.08)) = 0.005
        [HideInInspector] _OcclusionStrength ("Occlusion", Range(0, 1)) = 1.0
        [HideInInspector] _ClearCoatMask ("ClearCoat", Float) = 0.0
        [HideInInspector] _ClearCoatSmoothness ("ClearCoat Smoothness", Float) = 0.0
        [HideInInspector] _DetailAlbedoMapScale ("Detail", Range(0, 2)) = 1.0
        [HideInInspector] _DetailNormalMapScale ("Detail Normal", Range(0, 2)) = 1.0
        [HideInInspector] _Surface ("__surface", Float) = 0.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "Lit" "Queue" = "Geometry" }
        LOD 300

        Pass
        {
            Name "PielFP"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex LitPassVertex
            #pragma fragment PielFragment

            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            half _Envoltura;
            half4 _Sangre;
            half _Trasluz;
            half _Borde;
            // el rebote de la linterna (lo pone ReboteLinterna): xyz = punto, w = intensidad
            float4 _TN_RebotePos;
            half4 _TN_ReboteColor;

            half3 LuzPiel(BRDFData brdf, Light luz, half3 n, half3 v)
            {
                half nl = dot(n, luz.direction);
                half directa = saturate(nl);
                half envuelta = saturate((nl + _Envoltura) / (1.0h + _Envoltura));
                // lo que la envoltura agrega más allá del borde, rojizo
                half3 difusa = directa.xxx + (envuelta - directa) * _Sangre.rgb;
                // a trasluz: la luz que llega por detrás y atraviesa los dedos
                half atras = pow(saturate(dot(v, -luz.direction)), 4.0h) * _Trasluz * (1.0h - directa);
                half atenuacion = luz.distanceAttenuation * luz.shadowAttenuation;
                half3 color = brdf.diffuse * (difusa + atras * _Sangre.rgb) * (luz.color * atenuacion);
                color += brdf.specular * DirectBRDFSpecular(brdf, n, luz.direction, v) * (luz.color * atenuacion * directa);
                return color;
            }

            half4 PielPBR(InputData inputData, SurfaceData surfaceData)
            {
                BRDFData brdfData;
                InitializeBRDFData(surfaceData, brdfData);
                BRDFData brdfDataClearCoat = (BRDFData)0;
                half4 shadowMask = CalculateShadowMask(inputData);
                AmbientOcclusionFactor aoFactor = CreateAmbientOcclusionFactor(inputData, surfaceData);
                uint meshRenderingLayers = GetMeshRenderingLayer();
                Light mainLight = GetMainLight(inputData, shadowMask, aoFactor);
                MixRealtimeAndBakedGI(mainLight, inputData.normalWS, inputData.bakedGI);

                half3 n = inputData.normalWS;
                half3 v = inputData.viewDirectionWS;
                half3 color = GlobalIllumination(brdfData, brdfDataClearCoat, 0.0,
                                                 inputData.bakedGI, aoFactor.indirectAmbientOcclusion, inputData.positionWS,
                                                 n, v, inputData.normalizedScreenSpaceUV);
                // borde de vello y grasa con la luz del ambiente
                half nv = saturate(dot(n, v));
                color += inputData.bakedGI * brdfData.diffuse * (_Borde * pow(1.0h - nv, 3.0h));

            #ifdef _LIGHT_LAYERS
                if (IsMatchingLightLayer(mainLight.layerMask, meshRenderingLayers))
            #endif
                    color += LuzPiel(brdfData, mainLight, n, v);

            #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
            #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
            #ifdef _LIGHT_LAYERS
                    if (IsMatchingLightLayer(light.layerMask, meshRenderingLayers))
            #endif
                        color += LuzPiel(brdfData, light, n, v);
                }
            #endif
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light light = GetAdditionalLight(lightIndex, inputData, shadowMask, aoFactor);
            #ifdef _LIGHT_LAYERS
                    if (IsMatchingLightLayer(light.layerMask, meshRenderingLayers))
            #endif
                        color += LuzPiel(brdfData, light, n, v);
                LIGHT_LOOP_END
            #endif
            #if defined(_ADDITIONAL_LIGHTS_VERTEX)
                color += inputData.vertexLighting * brdfData.diffuse;
            #endif

                // el rebote de la linterna: luz puntual sin sombra, solo para las manos
                float3 hacia = _TN_RebotePos.xyz - inputData.positionWS;
                float d2 = max(dot(hacia, hacia), 0.09);
                Light rebote = (Light)0;
                rebote.direction = half3(hacia * rsqrt(d2));
                rebote.color = _TN_ReboteColor.rgb;
                rebote.distanceAttenuation = _TN_RebotePos.w / d2;
                rebote.shadowAttenuation = 1.0h;
                color += LuzPiel(brdfData, rebote, n, v);

                color += surfaceData.emission;
                return half4(color, 1.0h);
            }

            void PielFragment(Varyings input, out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                SurfaceData surfaceData;
                InitializeStandardLitSurfaceData(input.uv, surfaceData);
                InputData inputData;
                InitializeInputData(input, surfaceData.normalTS, inputData);
                InitializeBakedGIData(input, inputData);
                half4 color = PielPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, inputData.fogCoord);
                outColor = color;
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        // profundidad, normales y sombra: las de URP/Lit (mismas propiedades)
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
    }

    FallBack "Universal Render Pipeline/Lit"
}
