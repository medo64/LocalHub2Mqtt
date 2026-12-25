namespace LocalHub2Mqtt;

using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;
using Serilog;

/// <summary>
/// Unknown device type.
/// </summary>
[DebuggerDisplay("{Information.Type}")]
public sealed class UnknownDevice : Device {

    internal UnknownDevice(YLDeviceInformation information)
        : base(information) {
        Log.Warning($"{nameof(UnknownDevice)} Unknown device {this}");
    }


    #region Updates

    /// <summary>
    /// Updates device from YoLink message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public override bool ProcessYLStateUpdate(MqttMessage message) {
        return false;
    }

    /// <summary>
    /// Updates device from HA message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public override bool ProcessHAStateUpdate(MqttMessage message) {
        return false;
    }

    /// <summary>
    /// Returns JSON payload for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<MqttMessage> ComposeYLStateGetMqttMessage(string netId) {
        return [];
    }

    /// <summary>
    /// Returns MQTT message for state set.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<MqttMessage> ComposeYLStateSetMqttMessage(string netId) {
        return [];
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant device setup.
    /// </summary>
    public override IEnumerable<MqttMessage> ComposeHADeviceSetupMqttMessage() {
        return [];
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant state update.
    /// </summary>
    public override IEnumerable<MqttMessage> ComposeHAStateSetMqttMessage() {
        return [];
    }

    #endregion Updates

}
