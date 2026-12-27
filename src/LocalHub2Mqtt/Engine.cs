namespace LocalHub2Mqtt;

using System;
using System.Collections.Concurrent;
using System.Net;
using MQTTnet.Protocol;
using Serilog;

internal sealed class Engine : IDisposable {

    public Engine(string localhubHost, string localhubNet, string localhubClient, string localhubSecret, string mqttHost, int mqttPort, string mqttUserName, string mqttPassword) {
        YLConnection = new YoLinkConnection(localhubHost, localhubNet, localhubClient, localhubSecret);
        HAConnection = new HAMqttConnection(mqttHost, mqttPort, mqttUserName, mqttPassword);
    }

    private readonly YoLinkConnection YLConnection;
    private readonly HAMqttConnection HAConnection;
    private bool? IsAlive;

    /// <summary>
    /// Gets if both YoLink and HA connections are up and running.
    /// </summary>
    public bool IsConnected {
        get { return YLConnection.IsConnected && HAConnection.IsConnected; }
    }

    public void Start() {
        if (IsAlive != null) { throw new InvalidOperationException("Engine has already been started."); }
        Log.Debug("Engine: Starting");

        YLConnection.DeviceAdded += OnYLDeviceAdded;
        YLConnection.DeviceRemoved += OnYLDeviceRemoved;
        //YLConnection.DeviceUpdated += OnYLDeviceUpdated;
        YLConnection.SendCrossMessage += OnYLSendCrossMessage;

        HAConnection.SendCrossMessage += OnHASendCrossMessage;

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
        }
    }

    private void OnYLDeviceRemoved(DeviceEventArgs e) {
        if (DevicesById.TryRemove(e.ID, out var oldDevice)) {
            HAConnection.RemoveDevice(oldDevice!);
        }
    }

    private void OnHASendCrossMessage(YLMqttMessageEventArgs args) {
        YLConnection.EnqueueMessage(args.Message);
    }

    private void OnYLSendCrossMessage(HAMqttMessageEventArgs args) {
        HAConnection.EnqueueMessage(args.Message);
    }


}
