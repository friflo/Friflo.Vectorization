Shader "Hidden/Friflo/SmGui"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _BaseVertex  ("Base Vertex",  Int) = 0
        _IndexOffset ("Index Offset", Int) = 0
        _ScissorRect ("Scissor Rect", Vector) = (0, 0, 0, 0)
        _UseScissorClip ("Use Scissor Clip", Float) = 0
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

            struct Vertex2d
            {
                float2 pos;
                float2 uv;
                uint color;
            };

            struct Attributes
            {
                uint vertexID : SV_VertexID;
            };

            struct Varyings
            {
                float4 positionHCS : SV_POSITION;
                float2 frag_uv : TEXCOORD0;
                float4 frag_color : TEXCOORD1;
                float2 frag_pos : TEXCOORD2;
            };

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);
            StructuredBuffer<Vertex2d> _SmGuiVertices;
            float4x4 _Projection;
            uint _BaseVertex;
            uint _IndexOffset;
            float4 _ScissorRect;
            float _UseScissorClip;

            // Convert sRGB color channels to linear space for Unity's linear pipeline.
            float3 UnpackSrgbToLinearApprox(float3 c)
            {
                float3 lo = c / 12.92;
                float3 hi = c * (c * (c * 0.305306011 + 0.682171111) + 0.012522878);
                return lerp(lo, hi, step(0.04045, c));
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                // Read vertex from procedural buffer with per-draw base offset.
                Vertex2d v = _SmGuiVertices[_BaseVertex + IN.vertexID];
                // Unpack packed 32-bit color identically to the Godot shader.
                OUT.frag_uv = v.uv;
                OUT.frag_pos = v.pos;
                float4 srgbColor = float4(
                    float (v.color & 0xffu) / 255.0,
                    float((v.color >> 8u) & 0xffu) / 255.0,
                    float((v.color >> 16u) & 0xffu) / 255.0,
                    float((v.color >> 24u) & 0xffu) / 255.0
                );
                // Convert packed sRGB vertex color to linear space while keeping alpha untouched.
                OUT.frag_color = float4(UnpackSrgbToLinearApprox(srgbColor.rgb), srgbColor.a);
                OUT.positionHCS = mul(_Projection, float4(v.pos, 0.0, 1.0));
                return OUT;
            }

            float4 frag(Varyings IN) : SV_Target
            {
                // Discard fragments outside GUI-space scissor bounds when enabled.
                if (_UseScissorClip > 0.5)
                {
                    clip(IN.frag_pos - _ScissorRect.xy);
                    clip(_ScissorRect.zw - IN.frag_pos);
                }

                // Match uTexture * frag_color from the Godot fragment stage.
                return SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, IN.frag_uv) * IN.frag_color;
            }
            ENDHLSL
        }
    }
}