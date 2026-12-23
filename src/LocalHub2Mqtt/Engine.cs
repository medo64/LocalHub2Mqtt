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


    private readonly ConcurrentDictionary<string, HAMqttDevice?> DevicesById = new ConcurrentDictionary<string, HAMqttDevice?>(StringComparer.OrdinalIgnoreCase);

    private void OnYLDeviceAdded(YoLinkDeviceEventArgs e) {
        var deviceInfo = new HAMqttDeviceInformation(e.Device.DeviceId, e.Device.DeviceName, "YoLink", e.Device.DeviceType);
        var newDevice = e.Device switch {
            YoLinkDoorSensorDevice => null,  // TODO
            YoLinkSwitchDevice => null,  // TODO
            YoLinkTHSensorDevice => new HAMqttTHSensorDevice(deviceInfo),
            _ => null,
        };
        if (newDevice != null) {
            HAConnection.AddDevice(e.Device.DeviceId, newDevice);
            DevicesById.TryAdd(e.Device.DeviceId, newDevice);
        }
    }

    private void OnYLDeviceRemoved(YoLinkDeviceEventArgs e) {
        HAConnection.RemoveDevice(e.Device.DeviceId);
        DevicesById.TryRemove(e.Device.DeviceId, out _);
    }

    private void OnYLDeviceUpdated(YoLinkDeviceEventArgs e) {
    }

    private void OnYLDeviceStateUpdated(YoLinkDeviceEventArgs e) {
        if (DevicesById.TryGetValue(e.Device.DeviceId, out var device)) {
            // TODO: Update device
        }
    }

}
