#include <metal_stdlib>
using namespace metal;

// Uniforms & bindings (vertex uniform slot 0)
struct ImUniforms
{
    float4x4 projection;
};

// Vertex shader stage
struct VertexInput
{
    float2 position [[attribute(0)]];
    float2 uv       [[attribute(1)]];
    float4 color    [[attribute(2)]];
};

struct VertexOutput
{
    float4 position [[position]];
    float2 uv       [[user(locn0)]];
    float4 color    [[user(locn1)]];
};

vertex VertexOutput vs_main(
    VertexInput input [[stage_in]],
    constant ImUniforms& uniforms [[buffer(0)]]) // maps cbuffer ImUniforms : register(b0, space1)
{
    VertexOutput output;

    // Transform 2D pixel position by orthogonal projection matrix
    output.position = uniforms.projection * float4(input.position, 0.0, 1.0);
    output.uv = input.uv;
    output.color = input.color;

    return output;
}

// Fragment shader stage
fragment float4 fs_main(
    VertexOutput input [[stage_in]],
    texture2d<float> u_texture [[texture(0)]], // maps Texture2D u_texture : register(t0, space2)
    sampler u_sampler [[sampler(0)]]) // maps SamplerState u_sampler : register(s0, space2)
{
    // Multiply texture color with vertex tint color
    return u_texture.sample(u_sampler, input.uv) * input.color;
}