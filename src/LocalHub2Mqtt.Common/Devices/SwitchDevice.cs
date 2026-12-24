namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json;
using LocalHub2Mqtt;
using Serilog;

/// <summary>
/// Switch device.
/// </summary>
public sealed class SwitchDevice : Device {

    internal SwitchDevice(YLDeviceInformation information)
        : base(information) {
    }


    /// <summary>
    /// Gets switch state.
    /// </summary>
    public SwitchState? SwitchState { get; private set; }


    #region Updates

    /// <summary>
    /// Updates device from YoLink message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public override bool ProcessYLStateUpdate(MqttMessage message) {
        var jsonDocument = message.PayloadAsJsonDocument;
        if (jsonDocument is null) { return false; }

        if ("report".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");
            if (!"Switch.setState".Equals(jsonEvent)) { return false; }
        } else if ("response".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if (!"Switch.getState".Equals(jsonMethod)) { return false; }
        }

        var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state");
        var newState = jsonState switch {
            "open" => LocalHub2Mqtt.SwitchState.On,
            "closed" => LocalHub2Mqtt.SwitchState.Off,
            _ => default(SwitchState?),
        };

        if (newState is not null) {
            SwitchState = newState;
            Log.Information($"{nameof(SwitchDevice)} updated state is {SwitchState}");
        }

        return base.ProcessYLStateUpdate(message);
    }

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<MqttMessage> ComposeYLStateUpdateMqttMessage(string netId) {
        return [
            new MqttMessage($"ylsubnet/{netId}/{YLDeviceInformation.ID}/request",
                JsonSerializer.Serialize(new {
                    method = "Switch.getState",
                    targetDevice = YLDeviceInformation.ID,
                    token = YLDeviceInformation.Token,
                    msgid = Guid.CreateVersion7().ToString(),
                    time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    @params = new { }
                })
            )
        ];
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant device setup.
    /// </summary>
    public override IEnumerable<MqttMessage> ComposeHADeviceSetupMqttMessage() {
        return [];  // TODO
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant state update.
    /// </summary>
    public override IEnumerable<MqttMessage> ComposeHAStateUpdateMqttMessage() {
        return [];  // TODO
    }

    #endregion Updates

}
