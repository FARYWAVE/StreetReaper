Shader "StreetReaper/RegisteredProp"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _Color ("Tint", Color) = (1,1,1,1)
        _EffectRect ("Effect bounds", Vector) = (-1,0,1,2)
        _RegistrationOffset ("Registration", Vector) = (0,0,0,0)
        _LayerMode ("Layer", Float) = 0
        _Pulse ("Light pulse", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "CanUseSpriteAtlas"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            Tags { "LightMode"="Universal2D" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float2 registeredPosition : TEXCOORD1; half4 color : COLOR; };
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float4 _EffectRect;
                float4 _RegistrationOffset;
                float _LayerMode;
                float _Pulse;
            CBUFFER_END
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS);
                o.uv = v.uv;
                o.registeredPosition = v.positionOS.xy + _RegistrationOffset.xy;
                o.color = v.color * _Color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 color = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv) * i.color;
                float2 p = i.registeredPosition;
                bool inside = p.x >= _EffectRect.x && p.y >= _EffectRect.y && p.x <= _EffectRect.z && p.y <= _EffectRect.w;
                if (_LayerMode < 0.5 && inside) discard;
                if (_LayerMode > 0.5 && _LayerMode < 1.5 && !inside) discard;
                if (_LayerMode > 1.5)
                {
                    half light = saturate((max(color.g, color.r) + color.b - 0.65h) * 3.0h);
                    color.rgb *= lerp(1.0h, (half)_Pulse, light);
                }
                return color;
            }
            ENDHLSL
        }
    }
}
