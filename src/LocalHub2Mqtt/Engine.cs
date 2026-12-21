namespace LocalHub2Mqtt;

using System;
using System.Net;
using Serilog;

internal sealed class Engine : IDisposable {

    public Engine(string localhubHost, string localhubNet, string localhubClient, string localhubSecret, IPAddress mqttIp, string mqttUserName, string mqttPassword) {
        YoConnection = new YoLinkConnection(localhubHost, localhubNet, localhubClient, localhubSecret);
    }

    private readonly YoLinkConnection YoConnection;
    private bool? IsAlive;

    public void Start() {
        if (IsAlive != null) { throw new InvalidOperationException("Engine has already been started."); }
        Log.Debug("Engine: Starting");
        YoConnection.Start();
        IsAlive = true;
        Log.Information("Engine: Started");

    }

    public void Stop() {
        if (IsAlive != true) { return; }
        Log.Debug("Engine: Stopping");
        YoConnection.Stop();
        IsAlive = false;
        Log.Information("Engine: Stopped");
    }

    void IDisposable.Dispose() {
        Stop();
        GC.SuppressFinalize(this);
    }

}
