namespace LocalHub2Mqtt;

using System;
using System.Collections.Concurrent;
using Serilog;
using LocalHub2Mqtt;

partial class HAMqttConnection {

    private readonly ConcurrentDictionary<string, Device> DevicesById = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Adds a new device/
    /// </summary>
    /// <param name="deviceId">Device identifier to use for lookup. Not the same as identifier found in device info.</param>
    /// <param name="newDevice">Device to add.</param>
    public void AddDevice(Device newDevice) {
        DevicesById.TryAdd(newDevice.ID, newDevice);
        Log.Information($"{nameof(HAMqttConnection)}: Added device {newDevice}");
        foreach (var mqttSetupMessage in newDevice.ComposeHADeviceSetupMqttMessage()) {
            PublishQueue.TryEnqueue(mqttSetupMessage);
            newDevice.YLStateUpdated += (_) => {
                foreach (var mqttMessage in newDevice.ComposeHAStateSetMqttMessage()) {
                    PublishQueue.TryEnqueue(mqttMessage);
                }
            };
            foreach (var mqttUpdateMessage in newDevice.ComposeHAStateSetMqttMessage()) {
                PublishQueue.TryEnqueue(mqttUpdateMessage);
            }
        }
    }

    /// <summary>
    /// Removes a new device/
    /// </summary>
    /// <param name="deviceId">Device ID to remove.</param>
    public void RemoveDevice(Device oldDevice) {
        if (DevicesById.TryRemove(oldDevice.ID, out _)) {
            Log.Information($"{nameof(HAMqttConnection)}: Removing device {oldDevice}");
            // TODO: remove from HA
        }
    }

}
