// Copyright (c) Ullrich Praetz - https://github.com/friflo. All rights reserved.
// See LICENSE file in the project root for full license information.

using System;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

// ReSharper disable ConvertToLambdaExpression
// ReSharper disable CheckNamespace
namespace Friflo.SmGui.Http;


/// <summary>
/// Convenience helpers for hosting SmGui WebGUI sessions in a <b>standalone</b> app.
/// </summary>
/// <remarks>
/// Creates a self-contained Kestrel host, e.g. for demos, tools and console apps.<br/>
/// Not required when integrating SmGui into an existing ASP.NET Core app (including IIS):<br/>
/// Call <see cref="SmGuiHttpExtensions.UseWebSocketGuiSessions"/> on your existing <see cref="WebApplication"/> instead.
/// </remarks>
public static class HttpUtils
{
    /// <summary>
    /// Creates and configures a lightweight <see cref="WebApplication"/> for hosting remote browser sessions.
    /// </summary>
    /// <remarks>
    /// Recommended modern approach using <see cref="WebApplicationBuilder"/>. Disables verbose framework logging
    /// and disables Nagle's algorithm (<c>NoDelay = true</c>) for minimal WebSocket latency.
    /// </remarks>
    public static WebApplication CreateWebApplication(EndPoint? endPoint, string[]? args = null)
    {
        var builder = WebApplication.CreateBuilder(args ?? []);
        
        // Disable verbose framework logging
        builder.Logging.ClearProviders();
        
        builder.WebHost.UseSockets(socketOptions => {
            // Deactivate Nagle-algorithm for low websocket latency
            socketOptions.NoDelay = true;
        });
        if (endPoint != null) {
            builder.WebHost.ConfigureKestrel(options => {
                try {
                    options.Listen(endPoint, listenOptions => {
                        listenOptions.UseHttps(); // Uses automatic dotnet dev-certs
                    });
                } catch (Exception ex) {
                    Console.WriteLine($"HTTP server WebSocket sessions disabled: Message: ({ex.Message})");
                    // Console.WriteLine("To use HTTP server for remote clients run >  dotnet dev-certs https --trust");
                }
            });
        }
        return builder.Build();
    }
    
    /// <summary>
    /// Starts the <see cref="WebApplication"/> and blocks until startup completes.
    /// </summary>
    /// <remarks>
    /// Run startup on a thread-pool thread to avoid SynchronizationContext deadlocks.<br/>
    /// This is required on frameworks like WPF, MAUI, WinUI, Uno, Avalonia, ... because their
    /// UI SynchronizationContext/Dispatcher can deadlock or throw re-entrancy errors when blocking synchronously.
    /// </remarks>
    public static void Start(WebApplication webApp)
    {
        Task.Run(() => {
            return webApp.StartAsync();
        }).GetAwaiter().GetResult();
    }
    
    /// <summary>
    /// Stops <see cref="WebApplication"/> and blocks until shutdown completes.
    /// </summary>
    /// <remarks>
    /// Shutdown runs on a thread-pool thread to avoid SynchronizationContext deadlocks.<br/>
    /// This is required on frameworks like WPF, MAUI, WinUI, Uno, Avalonia, ... because their
    /// UI SynchronizationContext/Dispatcher can deadlock or throw re-entrancy errors when blocking synchronously.
    /// </remarks>
    public static void Stop(WebApplication webApp)
    {
        Task.Run(() => {
            // force-disconnect all clients.
            using var disconnectCts = CancellationTokenSource.CreateLinkedTokenSource(webApp.Lifetime.ApplicationStopping);
            return webApp.StopAsync(disconnectCts.Token);
        }).GetAwaiter().GetResult();
    }
    
#region legacy setup
    /// <summary>
    /// Starts the Kestrel server asynchronously on a dedicated background task.
    /// </summary>
    /// <remarks>
    /// Legacy: Is used for legacy <see cref="CreateHostBuilder"/> setup.
    /// </remarks>
    [Obsolete("Use CreateWebApplication for a modern WebApplicationBuilder workflow.")]
    public static Task Start(IHost host)
    {
        // Dedicated background thread execution equivalent to TaskCreationOptions.LongRunning
        var serverTask = Task.Factory.StartNew(
            () => RunAsync(host),
            CancellationToken.None,
            TaskCreationOptions.LongRunning,
            TaskScheduler.Default
        ).Unwrap();
        return serverTask;
    }
    
    private static async Task RunAsync(IHost host)
    {
        try
        {
            Console.WriteLine($"[+] Kestrel Server listening ...");
            await host.RunAsync();
        }
        catch (Exception ex)
        {
            // ReSharper disable once MethodHasAsyncOverload
            Console.Error.WriteLine($"[-] Critical Server error: {ex.Message}");
        }
    }
    
    /// <summary>
    /// Creates and configures a legacy <see cref="IHostBuilder"/> for hosting WebGUI sessions.
    /// </summary>
    /// <remarks>
    /// Legacy approach using the Generic Host pattern. Consider using <see cref="CreateWebApplication"/> instead
    /// for a more direct, unnested setup.
    /// </remarks>
    [Obsolete("Use CreateWebApplication for a modern WebApplicationBuilder workflow.")]
    public static IHostBuilder CreateHostBuilder(EndPoint endPoint, AppConfig config, Uri webAppUri, string? webRoot = null)
    {
        var builder = Host.CreateDefaultBuilder();

        // Disable verbose framework logging
        builder.ConfigureLogging(logging => logging.ClearProviders());

        builder.ConfigureWebHostDefaults(webBuilder =>
        {
            webBuilder.UseSockets(socketOptions => {
                // deactivate Nagle-algorithm for low websocket latency
                socketOptions.NoDelay = true;
            });
            webBuilder.UseKestrel(options => {
                options.Listen(endPoint, listenOptions => {  
                    listenOptions.UseHttps(); // uses automatically dotnet dev-certs
                });
            });

            webBuilder.Configure(app => {
                app.UseWebSocketGuiSessions(config, webAppUri, webRoot);
            });
        });

        return builder;
    }
#endregion
}