# Wasm Demo


### GitHub Pages Demo

Demos: https://friflo.github.io/Friflo.Vectorization/

GitHub Actions: [deploy-wasm.yml](https://github.com/friflo/Friflo.Vectorization/blob/main/.github/workflows/deploy-wasm.yml)



### PWA Deployment
To run the WASM app as PWA (Progressive Web App) add the `manifest.webmanifest` file at [wwwroot/index.html](wwwroot/index.html)

```html
<link rel="manifest" href="manifest.webmanifest"> <!-- uncomment to run as PWA -->
```

### Wasm AOT Build

delete folders: `bin` and `obj`
```shell
cd src/Demos/Wasm
dotnet restore
dotnet publish -f net10.0-browser -c Release
```

Host static WASM-AOT build locally 
```shell
dotnet serve -p 5010 -S -d bin/Release/net10.0-browser/publish/wwwroot/
```

Open WASM-AOT app in browser:  
https://localhost:5010/


