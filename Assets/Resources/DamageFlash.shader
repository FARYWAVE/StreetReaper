Shader "StreetReaper/DamageFlash"
{
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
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
            #include "Packages/com.unity.render-pipelines.universal/Shaders/2D/Include/Core2D.hlsl"
            struct Attributes { float3 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half alpha : TEXCOORD1; };
            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(UnityFlipSprite(v.positionOS, unity_SpriteProps.xy));
                o.uv = v.uv;
                o.alpha = v.color.a * unity_SpriteColor.a;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                return half4(1, 1, 1, SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a * i.alpha);
            }
            ENDHLSL
        }
    }
}
