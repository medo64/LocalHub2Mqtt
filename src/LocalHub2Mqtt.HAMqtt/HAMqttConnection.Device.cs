namespace LocalHub2Mqtt;

using System;
using System.Collections.Concurrent;
using Serilog;

partial class HAMqttConnection {

    private readonly ConcurrentDictionary<string, HAMqttDevice> DevicesById = new ConcurrentDictionary<string, HAMqttDevice>(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Adds a new device/
    /// </summary>
    /// <param name="deviceId">Device identifier to use for lookup. Not the same as identifier found in device info.</param>
    /// <param name="newDevice">Device to add.</param>
    public void AddDevice(string deviceId, HAMqttDevice newDevice) {
        DevicesById.TryAdd(deviceId, newDevice);
        Log.Information($"{nameof(HAMqttConnection)}: Added device {newDevice}");
        var messages = newDevice.GetSensorMqttMessage();
        foreach (var message in messages) {
            PublishQueue.Enqueue(message);
        }
    }

    /// <summary>
    /// Removes a new device/
    /// </summary>
    /// <param name="deviceId">Device ID to remove.</param>
    public void RemoveDevice(string deviceId) {
        if (DevicesById.TryRemove(deviceId, out var oldDevice)) {
            Log.Information($"{nameof(HAMqttConnection)}: Removing device {oldDevice}");
            // TODO: remove device in MQTT
        }
    }

}
