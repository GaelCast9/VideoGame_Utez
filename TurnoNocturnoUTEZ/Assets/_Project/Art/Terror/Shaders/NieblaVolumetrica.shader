Shader "Hidden/TurnoNocturno/NieblaVolumetrica"
{
    // Tema de terror (2026-09-19): la niebla volumétrica (la dibuja NieblaVolumetrica.cs).
    //   Pase 0 "Rayos": por píxel (a media resolución), de la cámara a lo que hay enfrente en N
    //   pasos. Cada paso suma la luz que la niebla le quita a las luces del clúster de Forward+
    //   (lámparas y linterna, con sombra) según el ángulo (Henyey-Greenstein) más la del ambiente,
    //   y se come lo de atrás. Sale rgb = luz de la niebla, a = lo que deja pasar.
    //   Pase 1 "Mezcla": color × a + rgb, subiendo de media a completa con las 4 vecinas pesadas
    //   por parecido de profundidad (sin halos en los bordes de lo que está enfrente).
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

        float _Densidad;
        float3 _AmbienteNiebla;
        float _LuzNiebla;
        float _Anisotropia;
        float _CaidaAltura;
        float _Jirones;
        float _VelocidadNiebla;
        float _DistanciaNiebla;
        float _PasosNiebla;
        float _CuadroNiebla;
        float4 _NieblaTexel;

        // los mismos globales que el shader Deterioro (los pone CapaTerror)
        float _TN_PisoY;
        float _TN_Entrepiso;

        float AlturaSobrePiso(float y)
        {
            float entre = _TN_Entrepiso > 0.5 ? _TN_Entrepiso : 3.5;
            float piso = _TN_Entrepiso > 0.5 ? _TN_PisoY : 0.04;
            return fmod(y - piso + entre * 64.0, entre);
        }
        ENDHLSL

        Pass
        {
            Name "Rayos"

            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Rayos
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            // (sin sombras suaves: en la niebla una muestra basta y cada paso la pagaría)

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Random.hlsl"

            TEXTURE3D(_Ruido3D);
            SAMPLER(sampler_Ruido3D);

            float Densidad(float3 p)
            {
                float h = AlturaSobrePiso(p.y);
                // más espesa junto al piso, sin llegar a cero arriba
                float d = _Densidad * (0.35 + 0.65 * exp(-h / max(_CaidaAltura, 0.05)));
                float3 q = p * 0.16 + float3(0.6, 0.08, 0.35) * (_Time.y * _VelocidadNiebla);
                float a = SAMPLE_TEXTURE3D_LOD(_Ruido3D, sampler_Ruido3D, q, 0).r;
                float b = SAMPLE_TEXTURE3D_LOD(_Ruido3D, sampler_Ruido3D, q * 2.6 + 0.37, 0).r;
                float jiron = saturate(a * 0.7 + b * 0.3);
                return d * lerp(1.0, 0.2 + 1.6 * jiron, _Jirones);
            }

            // Henyey-Greenstein, con la isotrópica valiendo 1
            float Fase(float c, float g)
            {
                float g2 = g * g;
                return (1.0 - g2) / pow(max(1.0 + g2 - 2.0 * g * c, 1e-4), 1.5);
            }

            float4 Rayos(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float prof = SampleSceneDepth(uv);
            #if UNITY_REVERSED_Z
                bool nada = prof <= 1e-7;
            #else
                bool nada = prof >= 1.0 - 1e-7;
                prof = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, prof);
            #endif
                float3 punto = ComputeWorldSpacePosition(uv, prof, UNITY_MATRIX_I_VP);
                float3 cam = GetCameraPositionWS();
                float3 rayo = punto - cam;
                float largo = length(rayo);
                float3 dir = rayo / max(largo, 1e-4);
                largo = nada ? _DistanciaNiebla : min(largo, _DistanciaNiebla);

                int n = max(4, (int)_PasosNiebla);
                float paso = largo / n;
                float azar = InterleavedGradientNoise(input.positionCS.xy, (int)_CuadroNiebla);

                float3 luz = 0;
                float pasa = 1.0;
                InputData inputData = (InputData)0;
                inputData.normalizedScreenSpaceUV = uv;

                [loop]
                for (int k = 0; k < n; k++)
                {
                    float s = (k + azar) * paso;
                    float3 p = cam + dir * s;
                    float dens = Densidad(p);
                    float3 L = _AmbienteNiebla;
                    inputData.positionWS = p;
                    // el polvo pegado al ojo no se ve (está desenfocado y es poquito): sin esto, el
                    // haz de la linterna hacía una pared de luz justo enfrente de la cámara
                    float cerca = smoothstep(0.5, 2.5, s);
                #if USE_CLUSTER_LIGHT_LOOP
                    LIGHT_LOOP_BEGIN(0)
                        Light l = GetAdditionalLight(lightIndex, p, half4(1, 1, 1, 1));
                        // tope a la caída: junto a la lente o al tubo saldría un manchón
                        float at = min(l.distanceAttenuation, 1.2) * l.shadowAttenuation;
                        L += l.color * (at * Fase(dot(l.direction, dir), _Anisotropia) * _LuzNiebla * cerca);
                    LIGHT_LOOP_END
                #endif
                    float t = exp(-dens * paso);
                    luz += pasa * L * (1.0 - t);
                    pasa *= t;
                }
                return float4(luz, pasa);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Mezcla"

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Mezcla

            TEXTURE2D(_NieblaTex);

            float4 Mezcla(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float3 color = SAMPLE_TEXTURE2D_X(_BlitTexture, sampler_PointClamp, uv).rgb;
                float zc = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);

                float2 t = _NieblaTexel.xy;
                float2 f = uv / t - 0.5;
                float2 i0 = floor(f);
                float2 fr = f - i0;
                float4 suma = 0;
                float pesos = 0;
                [unroll]
                for (int j = 0; j < 2; j++)
                {
                    [unroll]
                    for (int i = 0; i < 2; i++)
                    {
                        float2 u = (i0 + float2(i, j) + 0.5) * t;
                        float z = LinearEyeDepth(SampleSceneDepth(u), _ZBufferParams);
                        float wb = (i == 1 ? fr.x : 1.0 - fr.x) * (j == 1 ? fr.y : 1.0 - fr.y);
                        float wz = 1.0 / (0.02 + 60.0 * abs(z - zc) / max(zc, 0.05));
                        float w = wb * wz + 1e-6;
                        suma += SAMPLE_TEXTURE2D_LOD(_NieblaTex, sampler_PointClamp, u, 0) * w;
                        pesos += w;
                    }
                }
                float4 niebla = suma / pesos;
                return float4(color * niebla.a + niebla.rgb, 1.0);
            }
            ENDHLSL
        }
    }
}
