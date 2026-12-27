namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Text.Json;
using Serilog;

/// <summary>
/// Motion sensor.
/// https://doc.yosmart.com/docs/yolinkapi/MotionSensor
/// </summary>
public sealed class MotionSensorDevice : Device {

    internal MotionSensorDevice(YLDeviceInformation deviceInformation)
        : base(deviceInformation) {
    }


    /// <summary>
    /// Gets state.
    /// </summary>
    public MotionState? State { get; private set; }


    #region Updates

    /// <summary>
    /// Updates device from YoLink message.
    /// Will return any HA message that needs to be sent.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public override IEnumerable<HAMqttMessage> ProcessYLStateUpdate(YLMqttMessage message) {
        return ProcessYLStateUpdate(message, anyUpdate: false);
    }

    /// <summary>
    /// Updates device from YoLink message.
    /// Will return any HA message that needs to be sent.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    /// <param name="anyUpdate">If true, an update has been made</param>
    protected override IEnumerable<HAMqttMessage> ProcessYLStateUpdate(YLMqttMessage message, bool anyUpdate) {
        var jsonDocument = message.PayloadAsJsonDocument;
        if (jsonDocument is null) { return []; }

        if ("report".Equals(message.TopicKind, StringComparison.Ordinal)) {
            if ("MotionSensor.setState".Equals(JsonHelpers.GetString(jsonDocument, "event"))) {
                var newState = JsonHelpers.GetString(jsonDocument, "data", "state", "state") switch {
                    "normal" => MotionState.Clear,
                    "alert" => MotionState.Detected,
                    _ => default(MotionState?),
                };
                if ((newState is not null) && (State != newState)) {
                    State = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(MotionSensorDevice)} {this}: YL report updated state to {State}");
                }
            }
        } else if ("response".Equals(message.TopicKind, StringComparison.Ordinal)) {
            if ("MotionSensor.getState".Equals(JsonHelpers.GetString(jsonDocument, "method"))) {
                var newState = JsonHelpers.GetString(jsonDocument, "data", "state", "state") switch {
                    "normal" => MotionState.Clear,
                    "alert" => MotionState.Detected,
                    _ => default(MotionState?),
                };
                if ((newState is not null) && (State != newState)) {
                    State = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(MotionSensorDevice)} {this}: YL response updated state to {State}");
                }
            }
        }

        return base.ProcessYLStateUpdate(message, anyUpdate);
    }

    /// <summary>
    /// Updates device from HA message.
    /// Will return any YoLink message that needs to be sent.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public override IEnumerable<YLMqttMessage> ProcessHAStateUpdate(HAMqttMessage message) {
        return [];
    }

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<YLMqttMessage> ComposeYLStateGetMqttMessage(string netId) {
        return [
            new YLMqttMessage($"ylsubnet/{netId}/{YLDeviceInformation.ID}/request",
                JsonSerializer.Serialize(new {
                    method = "MotionSensor.getState",
                    targetDevice = YLDeviceInformation.ID,
                    token = YLDeviceInformation.Token,
                })
            )
        ];
    }

    /// <summary>
    /// Returns MQTT message for state set.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<YLMqttMessage> ComposeYLStateSetMqttMessage(string netId) {
        return [];
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant device setup.
    /// </summary>
    public override IEnumerable<HAMqttMessage> ComposeHADeviceSetupMqttMessage() {
        yield return new HAMqttMessage(
            $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/state/config",
            JsonSerializer.Serialize(new {
                name = "State",
                unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_state",
                state_topic = $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/state",
                device_class = "motion",
                payload_off = "CLEAR",
                payload_on = "NORMAL",
                expire_after= Settings.HAExpireAfter,
                device = new {
                    identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                    name = HADeviceInformation.Name,
                    manufacturer = HADeviceInformation.Manufacturer,
                    model = HADeviceInformation.Model,
                }
            })
        );

        foreach (var message in base.ComposeHADeviceSetupMqttMessage()) { yield return message; }
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant state update.
    /// </summary>
    public override IEnumerable<HAMqttMessage> ComposeHAStateSetMqttMessage() {
        if (State is not null) {
            Log.Debug($"{nameof(SwitchDevice)} {this}: HA requesting state update to {State}");
            yield return new HAMqttMessage(
                $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/state",
                State switch {
                    MotionState.Clear => "CLEAR",
                    MotionState.Detected => "DETECTED",
                    _ => "",
                }
            );
        }

        foreach (var message in base.ComposeHAStateSetMqttMessage()) { yield return message; }
    }

    #endregion Updates

}
