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
        Log.Debug($"{nameof(UnknownDevice)} Unknown device {this}");
    }


    #region Updates

    /// <summary>
    /// Returns JSON payload for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<MqttMessage> ComposeYLStateUpdateMqttMessage(string netId) {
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
    public override IEnumerable<MqttMessage> ComposeHAStateUpdateMqttMessage() {
        return [];
    }

    #endregion Updates

}
