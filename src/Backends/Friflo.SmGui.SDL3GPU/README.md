# Friflo.SmGui.SDL3GPU


SmGui backend for SDL3 GPU: https://github.com/edwardgushchin/SDL3-CS


## Compile shaders

```powershell
cd shaders

curl.exe --data-binary "@draw2d.hlsl" -H "Content-Type: text/plain" "https://shadercross.online/compile/hlsl/spirv/vertex?entrypoint=vs_main"   -o draw2d.vert.spv
curl.exe --data-binary "@draw2d.hlsl" -H "Content-Type: text/plain" "https://shadercross.online/compile/hlsl/spirv/fragment?entrypoint=fs_main" -o draw2d.frag.spv

```