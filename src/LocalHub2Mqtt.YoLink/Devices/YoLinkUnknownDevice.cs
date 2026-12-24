namespace LocalHub2Mqtt;

using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;

/// <summary>
/// Unknown device type.
/// </summary>
[DebuggerDisplay("{Information.Type}")]
public sealed class YoLinkUnknownDevice : YoLinkDevice {

    internal YoLinkUnknownDevice(YoLinkDeviceInformation information)
        : base(information) {
        Log.Debug($"Unknown device {information.DeviceId} of type {information.Type}");
    }

    /// <summary>
    /// Returns JSON payload for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    internal override MqttMessage? GetStateUpdateMqttMessage(string netId) {
        return null;
    }

}
