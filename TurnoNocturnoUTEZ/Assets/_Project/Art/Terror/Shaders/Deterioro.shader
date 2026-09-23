Shader "TurnoNocturno/Deterioro"
{
    // Tema de terror (2026-09-19). La pieza horneada del kit (la misma de la versión normal) con
    // el abandono encima, dibujado en coordenadas de MUNDO para que cada tramo del pasillo se
    // descascare distinto aunque las piezas sean idénticas:
    //   · pintura vieja (desteñida y amarillenta) que se cae a placas, con el aplanado gris
    //     debajo, la sombra bajo el borde de la escama y el borde en relieve,
    //   · mugre en nube, chorros de agua que bajaron por el muro, manchas de humedad con aureola
    //     (plafón), humedad al pie del muro, polvo en lo que mira hacia arriba, óxido en metal.
    // Vidrio y metal pulido (suavidad o metal altos en el horneado) no se pelan.
    // Las propiedades de arriba se llaman como las de URP/Lit: el material de terror se hace
    // copiando el normal y cambiándole el shader (Tools → TurnoNocturno → Tema).
    // Las texturas salen de 05-arte/blender/terror/texturas_deterioro.py.
    Properties
    {
        [MainTexture] _BaseMap ("Color", 2D) = "white" {}
        [MainColor] _BaseColor ("Tinte", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Normal", 2D) = "bump" {}
        _BumpScale ("Fuerza del normal", Float) = 1.0
        _MetallicGlossMap ("Metal (R) y suavidad (A)", 2D) = "white" {}
        _Smoothness ("Suavidad", Range(0, 1)) = 0.5
        _Metallic ("Metal (sin mapa)", Range(0, 1)) = 0.0
        _EmissionMap ("Emisión", 2D) = "white" {}
        [HDR] _EmissionColor ("Color de emisión", Color) = (0, 0, 0)
        _OcclusionMap ("Oclusión", 2D) = "white" {}
        _OcclusionStrength ("Fuerza de la oclusión", Range(0, 1)) = 1.0

        [Header(Deterioro)]
        [NoScaleOffset] _DescascaradoTex ("Descascarado (R campo, G grietas, B placa, A poros)", 2D) = "gray" {}
        [NoScaleOffset] _MugreTex ("Mugre (R mugre, G chorros, B humedad, A variación)", 2D) = "gray" {}
        _Escala ("Metros por repetición", Float) = 2.4
        [Toggle] _Local ("En coordenadas del objeto (para lo que se mueve)", Float) = 0
        _Semilla ("Desfase (cambia el dibujo)", Float) = 0
        _Envejecido ("Pintura vieja", Range(0, 1)) = 0.5
        _Pelado ("Pintura caída", Range(0, 1)) = 0
        _PeladoAbajo ("Más caída cerca del piso", Range(0, 1)) = 0.5
        _ColorSustrato ("Color bajo la pintura", Color) = (0.47, 0.46, 0.43, 1)
        _Grietas ("Grietas en la pintura", Range(0, 1)) = 0.3
        _Relieve ("Relieve de las escamas", Range(0, 3)) = 1
        _Mugre ("Mugre", Range(0, 1)) = 0.4
        _ColorMugre ("Tinte de la mugre", Color) = (0.62, 0.55, 0.45, 1)
        _Escurrido ("Chorros de agua", Range(0, 1)) = 0
        _Agua ("Manchas de humedad", Range(0, 1)) = 0
        _ColorAgua ("Tinte de la humedad", Color) = (0.72, 0.58, 0.38, 1)
        _Oxido ("Óxido", Range(0, 1)) = 0
        _ColorOxido ("Color del óxido", Color) = (0.42, 0.20, 0.08, 1)
        _Humedad ("Humedad al pie del muro (m)", Range(0, 1.5)) = 0
        _Polvo ("Polvo en lo que mira hacia arriba", Range(0, 1)) = 0
        _ColorPolvo ("Color del polvo", Color) = (0.52, 0.50, 0.46, 1)
        _Protege ("Respetar vidrio y metal", Range(0, 1)) = 1
        _EmisionSucia ("La mugre apaga la emisión", Range(0, 1)) = 0.35

        // las demás que lee LitInput (DeterioroInput.hlsl)
        [HideInInspector] _Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.5
        [HideInInspector] _SpecColor ("Specular", Color) = (0.2, 0.2, 0.2)
        [HideInInspector] _Parallax ("Parallax", Range(0.005, 0.08)) = 0.005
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
            Name "Deterioro"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex LitPassVertex
            #pragma fragment DeterioroFragment

            #pragma shader_feature_local _NORMALMAP
            #pragma shader_feature_local_fragment _METALLICSPECGLOSSMAP
            #pragma shader_feature_local_fragment _EMISSION
            #pragma shader_feature_local_fragment _OCCLUSIONMAP
            #pragma shader_feature_local_fragment _SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A
            #pragma shader_feature_local_fragment _SPECULARHIGHLIGHTS_OFF
            #pragma shader_feature_local_fragment _ENVIRONMENTREFLECTIONS_OFF
            #pragma shader_feature_local _RECEIVE_SHADOWS_OFF

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _DBUFFER_MRT1 _DBUFFER_MRT2 _DBUFFER_MRT3
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            #pragma multi_compile _ SHADOWS_SHADOWMASK
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing

            // la posición en el mundo siempre (el deterioro se dibuja con ella)
            #define REQUIRES_WORLD_SPACE_POS_INTERPOLATOR
            #include "DeterioroInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitForwardPass.hlsl"

            TEXTURE2D(_DescascaradoTex); SAMPLER(sampler_DescascaradoTex);
            TEXTURE2D(_MugreTex);        SAMPLER(sampler_MugreTex);

            // Piso del nivel y altura de piso a piso (globales; los pone CapaTerror). Con 0.04 y
            // 3.50 m sirve igual para la planta baja y la alta: todo el edificio va en las mismas
            // coordenadas de mundo.
            float _TN_PisoY;
            float _TN_Entrepiso;

            float AlturaSobrePiso(float y)
            {
                float entre = _TN_Entrepiso > 0.5 ? _TN_Entrepiso : 3.5;
                float piso = _TN_Entrepiso > 0.5 ? _TN_PisoY : 0.04;
                return fmod(y - piso + entre * 64.0, entre);
            }

            // triplanar: cada cara toma la textura del plano que más la mira (con desfases
            // distintos por plano, para que dos muros en esquina no se vean calcados)
            half4 Triplanar(TEXTURE2D_PARAM(tex, smp), float3 p, float3 w)
            {
                half4 a = SAMPLE_TEXTURE2D(tex, smp, p.zy + float2(0.37, 0.11));
                half4 b = SAMPLE_TEXTURE2D(tex, smp, p.xz + float2(0.71, 0.29));
                half4 c = SAMPLE_TEXTURE2D(tex, smp, p.xy + float2(0.13, 0.83));
                return a * w.x + b * w.y + c * w.z;
            }

            void DeterioroFragment(Varyings input, out half4 outColor : SV_Target0
            #ifdef _WRITE_RENDERING_LAYERS
                , out uint outRenderingLayers : SV_Target1
            #endif
            )
            {
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                SurfaceData s;
                InitializeStandardLitSurfaceData(input.uv, s);
                InputData d;
                InitializeInputData(input, s.normalTS, d);
                InitializeBakedGIData(input, d);

                float3 pos = input.positionWS;
                float3 nGeo = normalize(input.normalWS);
                float3 p = pos;
                float3 nPlano = nGeo;
                if (_Local > 0.5)
                {
                    p = TransformWorldToObject(pos);
                    nPlano = normalize(TransformWorldToObjectDir(nGeo));
                }
                p = p / max(_Escala, 0.05) + _Semilla * float3(0.37, 0.11, 0.73);
                float3 w = pow(abs(nPlano), 6.0);
                w /= (w.x + w.y + w.z + 1e-5);

                half4 D = Triplanar(TEXTURE2D_ARGS(_DescascaradoTex, sampler_DescascaradoTex), p, w);
                half4 M = Triplanar(TEXTURE2D_ARGS(_MugreTex, sampler_MugreTex), p * 0.45, w);
                // chorros: solo en lo vertical, con la textura estirada hacia abajo
                float2 uvChorro = (abs(nPlano.x) > abs(nPlano.z) ? p.zy : p.xy) * float2(1.0, 0.42);
                half chorro = SAMPLE_TEXTURE2D(_MugreTex, sampler_MugreTex, uvChorro + float2(0.5, 0.0)).g * (1.0h - w.y);

                float h = AlturaSobrePiso(pos.y);
                half3 col = s.albedo;
                half lum = dot(col, half3(0.299h, 0.587h, 0.114h));
                half protegido = _Protege * saturate(max((s.smoothness - 0.72h) * 5.0h, (s.metallic - 0.4h) * 3.0h));
                half libre = 1.0h - protegido;

                // pintura vieja: desteñida, amarillenta y un poco más oscura; pierde el brillo
                // (gris verdoso, como la pintura vieja de la referencia)
                half3 vieja = lerp(col, lum * half3(0.97h, 1.0h, 0.9h), 0.65h) * 0.86h;
                col = lerp(col, vieja, _Envejecido * libre);
                s.smoothness *= 1.0h - 0.6h * _Envejecido * libre;

                // pintura que se cae (más cerca del piso)
                half cant = saturate(_Pelado * libre * (1.0h + _PeladoAbajo * saturate(1.0h - h / 1.1h)));
                half umbral = 1.0h - cant;
                half campo = D.r;
                half hay = step(0.001h, cant);
                half cae = smoothstep(umbral - 0.008h, umbral + 0.008h, campo) * hay;
                half borde = saturate(1.0h - abs(campo - umbral) / 0.016h) * hay;
                half sombraEscama = saturate(1.0h - (campo - umbral) / 0.05h) * cae;
                half3 sustrato = _ColorSustrato.rgb * (0.8h + 0.42h * D.a) * (0.92h + 0.16h * M.a);
                sustrato *= 1.0h - 0.5h * sombraEscama;
                half3 pintura = col * (0.975h + 0.05h * D.b);
                pintura *= 1.0h - _Grietas * 0.6h * D.g * libre;
                pintura = lerp(pintura, pintura * 1.22h + 0.02h, borde * (1.0h - cae) * 0.8h);
                col = lerp(pintura, sustrato, cae);
                s.smoothness = lerp(s.smoothness, 0.06h, cae);
                s.metallic = lerp(s.metallic, 0.0h, cae);
                s.occlusion *= 1.0h - 0.4h * sombraEscama;

                // mugre en nube
                half mugre = saturate((M.r - (1.0h - _Mugre)) / max(_Mugre, 0.05h)) * _Mugre;
                col = lerp(col, col * _ColorMugre.rgb, saturate(mugre * 1.3h));
                s.smoothness *= 1.0h - 0.5h * mugre;

                // humedad al pie del muro: banda oscura de borde irregular con su línea de marea
                half alto = _Humedad * (0.7h + 0.6h * M.a);
                half pie = (1.0h - smoothstep(alto * 0.55h, alto, h)) * step(0.01h, _Humedad) * (1.0h - w.y);
                half marea = saturate(1.0h - abs(h - alto) / 0.025h) * step(0.01h, _Humedad) * (1.0h - w.y);
                col = lerp(col, col * _ColorMugre.rgb * 0.9h, pie * 0.75h);
                col *= 1.0h - marea * 0.3h;

                // chorros de agua sucia
                half ch = saturate(chorro * _Escurrido * 1.4h) * (1.0h - 0.5h * protegido);
                col = lerp(col, col * _ColorMugre.rgb, ch);

                // manchas de humedad (plafón): la mancha y su aureola más oscura
                half ta = 1.0h - _Agua;
                half hayAgua = step(0.001h, _Agua);
                half mancha = smoothstep(ta, ta + 0.05h, M.b) * hayAgua;
                half aureola = saturate(1.0h - abs(M.b - ta) / 0.012h) * hayAgua;
                col = lerp(col, col * _ColorAgua.rgb, mancha * 0.7h);
                col *= 1.0h - aureola * 0.4h;

                // óxido: donde el metal se descascaró y donde escurrió agua
                half ox = smoothstep(1.0h - _Oxido, 1.0h - _Oxido + 0.15h, M.r * 0.55h + D.r * 0.45h);
                ox = saturate(ox + ch * _Oxido * 0.6h) * step(0.001h, _Oxido);
                half3 colOxido = _ColorOxido.rgb * (0.6h + 0.8h * D.a) * (0.85h + 0.3h * D.b);
                col = lerp(col, colOxido, ox);
                s.metallic *= 1.0h - ox;
                s.smoothness = lerp(s.smoothness, 0.1h, ox);

                // polvo en lo que mira hacia arriba
                half arriba = saturate((nGeo.y - 0.55h) / 0.35h);
                half polvo = arriba * _Polvo * (0.55h + 0.45h * M.r);
                col = lerp(col, _ColorPolvo.rgb * (0.9h + 0.2h * D.a), polvo * 0.6h);
                s.smoothness *= 1.0h - polvo * 0.8h;

                s.albedo = col;
                s.emission *= 1.0h - _EmisionSucia * saturate(mugre + ox + polvo + ch);

                // relieve: espesor de la pintura y poros del aplanado, con las derivadas de pantalla
                // (sirve igual en cualquier plano); se apaga de lejos para que no titile
                float altura = ((1.0 - cae) * 1.0 + D.a * 0.15 * cae - D.g * 0.25 * (1.0 - cae) * _Grietas + ox * 0.3) * 0.0016 * _Relieve;
                float3 dpdx = ddx(pos);
                float3 dpdy = ddy(pos);
                float dhdx = ddx(altura);
                float dhdy = ddy(altura);
                float3 n0 = d.normalWS;
                float3 r1 = cross(dpdy, n0);
                float3 r2 = cross(n0, dpdx);
                float det = dot(dpdx, r1);
                float3 gradiente = sign(det) * (dhdx * r1 + dhdy * r2);
                float3 nRelieve = normalize(abs(det) * n0 - gradiente);
                float lejos = saturate((distance(pos, GetCameraPositionWS()) - 5.0) / 9.0);
                d.normalWS = normalize(lerp(nRelieve, n0, lejos));

            #ifdef _DBUFFER
                ApplyDecalToSurfaceData(input.positionCS, s, d);
            #endif

                half4 color = UniversalFragmentPBR(d, s);
                color.rgb = MixFog(color.rgb, d.fogCoord);
                color.a = 1.0h;
                outColor = color;
            #ifdef _WRITE_RENDERING_LAYERS
                outRenderingLayers = EncodeMeshRenderingLayer();
            #endif
            }
            ENDHLSL
        }

        // sombra, profundidad y normales: las de URP con el MISMO bloque de material (si se
        // usaran las de URP/Lit con UsePass, el shader dejaría de entrar al SRP Batcher)
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex ShadowPassVertex
            #pragma fragment ShadowPassFragment
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "DeterioroInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/ShadowCasterPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment
            #pragma multi_compile_instancing
            #include "DeterioroInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/DepthOnlyPass.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma shader_feature_local _NORMALMAP
            #pragma multi_compile_fragment _ _WRITE_RENDERING_LAYERS
            #pragma multi_compile_instancing
            #include "DeterioroInput.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/Shaders/LitDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
