namespace LocalHub2Mqtt;

using System;
using System.Collections.Concurrent;
using System.Net;
using Serilog;

internal sealed class Engine : IDisposable {

    public Engine(string localhubHost, string localhubNet, string localhubClient, string localhubSecret, IPAddress mqttIp, string mqttUserName, string mqttPassword) {
        YLConnection = new YoLinkConnection(localhubHost, localhubNet, localhubClient, localhubSecret);
        HAConnection = new HAMqttConnection(mqttIp.ToString(), mqttUserName, mqttPassword);
    }

    private readonly YoLinkConnection YLConnection;
    private readonly HAMqttConnection HAConnection;
    private bool? IsAlive;

    public void Start() {
        if (IsAlive != null) { throw new InvalidOperationException("Engine has already been started."); }
        Log.Debug("Engine: Starting");

        YLConnection.DeviceAdded += OnYLDeviceAdded;
        YLConnection.DeviceRemoved += OnYLDeviceRemoved;
        YLConnection.DeviceUpdated += OnYLDeviceUpdated;
        YLConnection.DeviceStateUpdated += OnYLDeviceStateUpdated;

        YLConnection.Start();
        HAConnection.Start();

        IsAlive = true;
        Log.Information("Engine: Started");

    }

    public void Stop() {
        if (IsAlive != true) { return; }
        Log.Debug("Engine: Stopping");
        YLConnection.Stop();
        HAConnection.Stop();
        IsAlive = false;
        Log.Information("Engine: Stopped");
    }

    void IDisposable.Dispose() {
        Stop();
        GC.SuppressFinalize(this);
    }


    private readonly ConcurrentDictionary<string, Device?> DevicesById = new(StringComparer.OrdinalIgnoreCase);

    private void OnYLDeviceAdded(DeviceEventArgs e) {
        if (DevicesById.TryAdd(e.ID, e.Device)) {
            HAConnection.AddDevice(e.Device);
            // TODO publish in HA
        }
    }

    private void OnYLDeviceRemoved(DeviceEventArgs e) {
        if (DevicesById.TryRemove(e.ID, out _)) {
            // TODO: remove from HA
        }
    }

    private void OnYLDeviceUpdated(DeviceEventArgs e) {
    }

    private void OnYLDeviceStateUpdated(DeviceEventArgs e) {
        if (DevicesById.TryGetValue(e.ID, out var device)) {
            // TODO: Update device
        }
    }

}
