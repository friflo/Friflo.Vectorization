// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Runtime.CompilerServices;
using Godot;
using Godot.Collections;

// ReSharper disable RedundantArgumentDefaultValue
// ReSharper disable ConvertToPrimaryConstructor
// ReSharper disable once CheckNamespace
namespace Friflo.SmGui.Godot;


public sealed class GodotGuiPipeline
{
    public              bool            IsDisposed => isDisposed;
    private             bool            isDisposed;

    internal readonly   RenderingDevice rd;
    internal readonly   Rid             shaderRid;
    internal readonly   long            vertexFormat;
    internal readonly   Rid[]           pipelines;
    internal            Rid             linearSampler;
    internal            Rid             nearestSampler;
    
    internal GodotGuiPipeline() {
        rd                      = RenderingServer.GetRenderingDevice();
        vertexFormat            = CreateVertexFormat(rd);
        var framebufferFormat   = CreateFramebufferFormat(rd);
        shaderRid               = CreateShaderProgram(rd);
        pipelines               = CreatePipelines(rd, shaderRid, framebufferFormat, vertexFormat);
        
        linearSampler           = CreateSampler(rd, RenderingDevice.SamplerFilter.Linear);
        nearestSampler          = CreateSampler(rd, RenderingDevice.SamplerFilter.Nearest);
    }
    
    internal void Dispose()
    {
        if (isDisposed) {
            return;
        }
        isDisposed = true;
        if (linearSampler.IsValid) {
            rd.FreeRid(linearSampler);
            linearSampler = default;
        }
        if (nearestSampler.IsValid) {
            rd.FreeRid(nearestSampler);
            nearestSampler = default;
        }

        foreach (var pipeline in pipelines) {
            rd.FreeRid(pipeline);
        }
        if (shaderRid.IsValid) {
            rd.FreeRid(shaderRid);
        }
    } 
    
        
        
    private static long CreateVertexFormat(RenderingDevice device)
    {
        // Vertex2D layout: position (vec2), uv (vec2), color (uint32 RGBA8) on binding 0.
        var stride = (uint)Unsafe.SizeOf<Vertex2D>();
        var attr0 = new RDVertexAttribute { Location = 0, Format = RenderingDevice.DataFormat.R32G32Sfloat, Offset =  0, Stride = stride };
        var attr1 = new RDVertexAttribute { Location = 1, Format = RenderingDevice.DataFormat.R32G32Sfloat, Offset =  8, Stride = stride };
        var attr2 = new RDVertexAttribute { Location = 2, Format = RenderingDevice.DataFormat.R32Uint,      Offset = 16, Stride = stride };
#if GODOT4_6_OR_GREATER
        // Set Binding only when targeting Godot 4.6 or newer.
        attr0.Binding = 0;
        attr1.Binding = 0;
        attr2.Binding = 0;
#endif
        var attrs = new Array<RDVertexAttribute> { attr0, attr1, attr2 };
        return device.VertexFormatCreate(attrs);
    }

    
    private static long CreateFramebufferFormat(RenderingDevice device)
    {
        var colorFormat = new RDAttachmentFormat {
            Format      = RenderingDevice.DataFormat.R8G8B8A8Unorm,
            Samples     = RenderingDevice.TextureSamples.Samples1,
            UsageFlags  = (uint)(RenderingDevice.TextureUsageBits.ColorAttachmentBit | RenderingDevice.TextureUsageBits.SamplingBit)
        };
        return device.FramebufferFormatCreate(new Array<RDAttachmentFormat> { colorFormat });
    }

    
    private static Rid CreateShaderProgram(RenderingDevice device)
    {
        var source = new RDShaderSource {
            SourceVertex = @"
#version 450
layout(location = 0) in vec2 in_pos;
layout(location = 1) in vec2 in_uv;
layout(location = 2) in uint in_color;
layout(push_constant, std430) uniform PushConstants {
    mat4 projection;
} pc;
layout(location = 0) out vec2 frag_uv;
layout(location = 1) out vec4 frag_color;
void main() {
    frag_uv = in_uv;
    frag_color = vec4(
        float(in_color & 0xffu) / 255.0,
        float((in_color >> 8u) & 0xffu) / 255.0,
        float((in_color >> 16u) & 0xffu) / 255.0,
        float((in_color >> 24u) & 0xffu) / 255.0
    );
    gl_Position = pc.projection * vec4(in_pos, 0.0, 1.0);
}",
            SourceFragment = @"
#version 450
layout(set = 0, binding = 0) uniform sampler2D uTexture;
layout(location = 0) in vec2 frag_uv;
layout(location = 1) in vec4 frag_color;
layout(location = 0) out vec4 out_color;
void main() {
    out_color = texture(uTexture, frag_uv) * frag_color;
}"
        };

        var spirv = device.ShaderCompileSpirVFromSource(source);
        if (spirv.CompileErrorVertex != "" || spirv.CompileErrorFragment != "") {
            return default;
        }
        return device.ShaderCreateFromSpirV(spirv);
    }
    
    
    private static Rid[] CreatePipelines(RenderingDevice device, Rid shader, long fbFormat, long vFormat)
    {
        if (!shader.IsValid || fbFormat < 0 || vFormat < 0) {
            return null!;
        }
        var pipelines = new Rid[6];
        for (int index = 0; index < pipelines.Length; index++)
        {
            var blendAttachment = CreateBlendStateAttachment((BlendState)index);
            var blendState = new RDPipelineColorBlendState {
                Attachments = new Array<RDPipelineColorBlendStateAttachment> { blendAttachment }
            };

            var pipeline = device.RenderPipelineCreate(
                shader,
                fbFormat,
                vFormat,
                RenderingDevice.RenderPrimitive.Triangles,
                new RDPipelineRasterizationState(),
                new RDPipelineMultisampleState(),
                new RDPipelineDepthStencilState(),
                blendState,
                0);
            pipelines[index] = pipeline;
        }
        return pipelines;
    }
    
    private static RDPipelineColorBlendStateAttachment CreateBlendStateAttachment(BlendState blendState)
    {
        switch (blendState)
        {
            case BlendState.Alpha: return new RDPipelineColorBlendStateAttachment {
                EnableBlend         = true,
                SrcColorBlendFactor = RenderingDevice.BlendFactor.SrcAlpha,
                DstColorBlendFactor = RenderingDevice.BlendFactor.OneMinusSrcAlpha,
                ColorBlendOp        = RenderingDevice.BlendOperation.Add,
                SrcAlphaBlendFactor = RenderingDevice.BlendFactor.One,
                DstAlphaBlendFactor = RenderingDevice.BlendFactor.OneMinusSrcAlpha,
                AlphaBlendOp        = RenderingDevice.BlendOperation.Add,
                WriteR = true, WriteG = true, WriteB = true, WriteA = true
            };
            case BlendState.Opaque: return new RDPipelineColorBlendStateAttachment {
                EnableBlend         = false,
                SrcColorBlendFactor = RenderingDevice.BlendFactor.One,
                DstColorBlendFactor = RenderingDevice.BlendFactor.Zero,
                ColorBlendOp        = RenderingDevice.BlendOperation.Add,
                SrcAlphaBlendFactor = RenderingDevice.BlendFactor.One,
                DstAlphaBlendFactor = RenderingDevice.BlendFactor.Zero,
                AlphaBlendOp        = RenderingDevice.BlendOperation.Add,
                WriteR = true, WriteG = true, WriteB = true, WriteA = true
            };
            case BlendState.Additive: return new RDPipelineColorBlendStateAttachment {
                EnableBlend         = true,
                SrcColorBlendFactor = RenderingDevice.BlendFactor.SrcAlpha,
                DstColorBlendFactor = RenderingDevice.BlendFactor.One,
                ColorBlendOp        = RenderingDevice.BlendOperation.Add,
                SrcAlphaBlendFactor = RenderingDevice.BlendFactor.Zero,
                DstAlphaBlendFactor = RenderingDevice.BlendFactor.One,
                AlphaBlendOp        = RenderingDevice.BlendOperation.Add,
                WriteR = true, WriteG = true, WriteB = true, WriteA = true
            };
            case BlendState.Multiply: return new RDPipelineColorBlendStateAttachment {
                EnableBlend         = true,
                SrcColorBlendFactor = RenderingDevice.BlendFactor.Zero,
                DstColorBlendFactor = RenderingDevice.BlendFactor.SrcColor,
                ColorBlendOp        = RenderingDevice.BlendOperation.Add,
                SrcAlphaBlendFactor = RenderingDevice.BlendFactor.Zero,
                DstAlphaBlendFactor = RenderingDevice.BlendFactor.One,
                AlphaBlendOp        = RenderingDevice.BlendOperation.Add,
                WriteR = true, WriteG = true, WriteB = true, WriteA = true
            };
            case BlendState.AddColors: return new RDPipelineColorBlendStateAttachment {
                EnableBlend         = true,
                SrcColorBlendFactor = RenderingDevice.BlendFactor.SrcColor,
                DstColorBlendFactor = RenderingDevice.BlendFactor.One,
                ColorBlendOp        = RenderingDevice.BlendOperation.Add,
                SrcAlphaBlendFactor = RenderingDevice.BlendFactor.Zero,
                DstAlphaBlendFactor = RenderingDevice.BlendFactor.One,
                AlphaBlendOp        = RenderingDevice.BlendOperation.Add,
                WriteR = true, WriteG = true, WriteB = true, WriteA = true
            };
            case BlendState.SubtractColors: return new RDPipelineColorBlendStateAttachment {
                EnableBlend         = true,
                SrcColorBlendFactor = RenderingDevice.BlendFactor.One,
                DstColorBlendFactor = RenderingDevice.BlendFactor.One,
                ColorBlendOp        = RenderingDevice.BlendOperation.ReverseSubtract,
                SrcAlphaBlendFactor = RenderingDevice.BlendFactor.Zero,
                DstAlphaBlendFactor = RenderingDevice.BlendFactor.One,
                AlphaBlendOp        = RenderingDevice.BlendOperation.Add,
                WriteR = true, WriteG = true, WriteB = true, WriteA = true
            };
        }
        throw new ArgumentOutOfRangeException(nameof(blendState));
    }
    
    private static Rid CreateSampler(RenderingDevice device, RenderingDevice.SamplerFilter filter)
    {
        var state = new RDSamplerState {
            MinFilter = filter,
            MagFilter = filter,
            RepeatU = RenderingDevice.SamplerRepeatMode.ClampToEdge,
            RepeatV = RenderingDevice.SamplerRepeatMode.ClampToEdge,
            RepeatW = RenderingDevice.SamplerRepeatMode.ClampToEdge
        };
        return device.SamplerCreate(state);
    }
}