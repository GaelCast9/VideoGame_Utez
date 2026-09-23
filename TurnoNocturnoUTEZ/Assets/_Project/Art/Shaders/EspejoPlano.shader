Shader "TurnoNocturno/EspejoPlano"
{
    // Vidrio de puerta que refleja: la textura la pinta una camara espejo (EspejoPlano.cs) y
    // se lee en coordenadas de PANTALLA, que es como funciona un reflejo plano de verdad.
    // El tinte y la mugre hacen que no parezca un espejo de bano: es un vidrio sucio de un
    // edificio abandonado.
    Properties
    {
        _ReflejoTex ("Reflejo (la pinta la camara espejo)", 2D) = "black" {}
        _BaseMap    ("Mugre del vidrio", 2D) = "white" {}
        _BaseColor  ("Tinte del vidrio", Color) = (0.34, 0.40, 0.42, 1)
        _Fuerza     ("Fuerza del reflejo", Range(0, 2)) = 0.95
        _Distorsion ("Distorsion (vidrio ondulado)", Range(0, 0.02)) = 0.0035
        _Fresnel    ("Fresnel (mas reflejo de canto)", Range(0, 4)) = 1.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+1" }

        Pass
        {
            Name "Espejo"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 pantalla   : TEXCOORD0;
                float2 uv         : TEXCOORD1;
                float3 normalWS   : TEXCOORD2;
                float3 vistaWS    : TEXCOORD3;
            };

            TEXTURE2D(_ReflejoTex); SAMPLER(sampler_ReflejoTex);
            TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                half   _Fuerza;
                half   _Distorsion;
                half   _Fresnel;
            CBUFFER_END

            Varyings vert (Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs p = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = p.positionCS;
                OUT.pantalla = ComputeScreenPos(p.positionCS);
                OUT.uv = TRANSFORM_TEX(IN.uv, _BaseMap);
                OUT.normalWS = TransformObjectToWorldNormal(IN.normalOS);
                OUT.vistaWS = GetWorldSpaceViewDir(p.positionWS);
                return OUT;
            }

            half4 frag (Varyings IN) : SV_Target
            {
                half4 mugre = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, IN.uv);

                // el vidrio viejo no es plano: la mugre desplaza un poco la lectura
                float2 uv = IN.pantalla.xy / max(IN.pantalla.w, 1e-5);
                uv += (mugre.rg - 0.5) * _Distorsion;
                half3 reflejo = SAMPLE_TEXTURE2D(_ReflejoTex, sampler_ReflejoTex, uv).rgb;

                // de frente casi no refleja, de canto refleja mucho (como el vidrio real)
                half3 n = normalize(IN.normalWS);
                half3 v = normalize(IN.vistaWS);
                half f = pow(1.0 - saturate(dot(n, v)), _Fresnel);
                half k = saturate(_Fuerza * (0.55 + 0.45 * f)) * mugre.a;

                half3 vidrio = _BaseColor.rgb * mugre.rgb;
                return half4(lerp(vidrio, reflejo * _BaseColor.rgb * 1.6, k), 1.0);
            }
            ENDHLSL
        }

        // sombra: el vidrio no proyecta, pero sí necesita depth para el resto del pipeline
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma vertex vertD
            #pragma fragment fragD
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 vertD (float4 positionOS : POSITION) : SV_POSITION
            {
                return GetVertexPositionInputs(positionOS.xyz).positionCS;
            }

            half4 fragD () : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Unlit"
}
