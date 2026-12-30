# Friflo.SmGui.SDL3GPU


SmGui backend for SDL3 GPU: https://github.com/edwardgushchin/SDL3-CS


## Compile shaders

Install `dxc.exe`
```powershell
winget install -e --id Microsoft.DirectX.ShaderCompiler
```

Compile shaders via `dxc.exe`

```powershell
cd shaders

dxc.exe -T vs_6_0 -E vs_main -spirv "-fspv-target-env=vulkan1.1" draw2d.hlsl -Fo draw2d.vert.spv
dxc.exe -T ps_6_0 -E fs_main -spirv "-fspv-target-env=vulkan1.1" draw2d.hlsl -Fo draw2d.frag.spv
```

Compile shaders via: https://shadercross.online

```powershell
curl.exe --data-binary "@draw2d.hlsl" -H "Content-Type: text/plain" "https://shadercross.online/compile/hlsl/spirv/vertex?entrypoint=vs_main"   -o draw2d.vert.spv
curl.exe --data-binary "@draw2d.hlsl" -H "Content-Type: text/plain" "https://shadercross.online/compile/hlsl/spirv/fragment?entrypoint=fs_main" -o draw2d.frag.spv
```


```powershell
.\spirv-cross.exe draw2d.frag.spv --vulkan-semantics --dump-resources
```
