Shader "Hidden/Friflo/SmGui"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Projection ("Projection", Matrix) = "identity" {}
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Transparent"
            "Queue" = "Transparent"
            "RenderPipeline" = "UniversalPipeline"
        }

        Blend SrcAlpha OneMinusSrcAlpha
        Cull Off
        ZWrite Off

        Pass
        {
            Name "SmGui"

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float2 in_pos : POSITION;
                float2 in_uv : TEXCOORD0;
                uint in_color : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 frag_uv : TEXCOORD0;
                half4 frag_color : TEXCOORD1;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            float4x4 _Projection;

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Unpack packed 32-bit color identically to the Godot shader.
                OUT.frag_uv = IN.in_uv;
                OUT.frag_color = half4(
                    float(IN.in_color & 0xffu) / 255.0,
                    float((IN.in_color >> 8u) & 0xffu) / 255.0,
                    float((IN.in_color >> 16u) & 0xffu) / 255.0,
                    float((IN.in_color >> 24u) & 0xffu) / 255.0
                );
                OUT.positionHCS = mul(_Projection, float4(IN.in_pos, 0.0, 1.0));
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                // Match uTexture * frag_color from the Godot fragment stage.
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.frag_uv) * IN.frag_color;
            }
            ENDHLSL
        }
    }
}