# Compile shaders


### Windows:
Compile shaders via `dxc.exe`

```powershell
dxc.exe -T vs_6_0 -E vs_main -spirv "-fspv-target-env=vulkan1.1" draw2d.hlsl -Fo draw2d.vert.spv
dxc.exe -T ps_6_0 -E fs_main -spirv "-fspv-target-env=vulkan1.1" draw2d.hlsl -Fo draw2d.frag.spv

dxc.exe -T vs_6_0 -E vs_main draw2d.hlsl -Fo draw2d.vert.dxil
dxc.exe -T ps_6_0 -E fs_main draw2d.hlsl -Fo draw2d.frag.dxil
```

Install `dxc.exe`
```powershell
winget install -e --id Microsoft.DirectX.ShaderCompiler
```


### macOS

```powershell
xcrun -sdk macosx metal -c draw2d.metal -o draw2d.air
xcrun -sdk macosx metallib draw2d.air -o draw2d.metallib
```



Alternatively compile shaders via: https://shadercross.online


```powershell
.\spirv-cross.exe draw2d.frag.spv --vulkan-semantics --dump-resources
```
