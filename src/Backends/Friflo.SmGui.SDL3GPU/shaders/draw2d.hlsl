// Uniforms & bindings (vertex uniform slot 0)
cbuffer ImUniforms : register(b0, space1)
{
    float4x4 projection;
};

// Fragment bindings (sampler/texture slot 0)
Texture2D u_texture : register(t0, space2);
SamplerState u_sampler : register(s0, space2);

// Vertex shader stage
struct VertexInput
{
    float2 position : TEXCOORD0;
    float2 uv       : TEXCOORD1;
    float4 color    : TEXCOORD2;
};

struct VertexOutput
{
    float4 position : SV_Position;
    float2 uv       : TEXCOORD0;
    float4 color    : TEXCOORD1;
};

VertexOutput vs_main(VertexInput input)
{
    VertexOutput output;

    // Transform 2D pixel position by orthogonal projection matrix
    output.position = mul(projection, float4(input.position, 0.0, 1.0));
    output.uv = input.uv;
    output.color = input.color;

    return output;
}

// Fragment shader stage
float4 fs_main(VertexOutput input) : SV_Target0
{
    // Multiply texture color with vertex tint color
    return u_texture.Sample(u_sampler, input.uv) * input.color;
}