// Brillo de los objetos que se pueden recoger (2026-11-22).
// Una capa encima del objeto, apenas inflada sobre su normal, que suma luz (Blend One One): poca en
// el centro y más en el borde (fresnel), así se lee la silueta del objeto a oscuras sin taparlo.
// Sin keywords (una sola variante) y en Resources: siempre entra al build. La intensidad la mueve
// BrilloObjeto.cs por renderer (MaterialPropertyBlock): late y se apaga con la distancia.
Shader "TurnoNocturno/BrilloObjeto"
{
    Properties
    {
        _Color ("Color", Color) = (1, 0.8, 0.46, 1)
        _Intensidad ("Intensidad", Float) = 1
        _Borde ("Potencia del borde", Float) = 1.8
        _Base ("Brillo del centro", Float) = 0.18
        _Grosor ("Grosor (m)", Float) = 0.004
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Transparent"
            "Queue" = "Transparent+20"
            "IgnoreProjector" = "True"
        }

        Pass
        {
            Name "Brillo"
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                half _Intensidad;
                half _Borde;
                half _Base;
                float _Grosor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
                float3 viewWS : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                float3 n = TransformObjectToWorldNormal(v.normalOS);
                float3 p = TransformObjectToWorld(v.positionOS.xyz) + n * _Grosor;
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = n;
                o.viewWS = GetWorldSpaceViewDir(p);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 v = normalize(i.viewWS);
                half borde = pow(1.0h - saturate(abs(dot(n, v))), _Borde);
                half k = (_Base + borde) * _Intensidad;
                return half4(_Color.rgb * k, 0);
            }
            ENDHLSL
        }
    }
}
