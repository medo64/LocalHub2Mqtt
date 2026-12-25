namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text.Json;
using LocalHub2Mqtt;
using Serilog;

/// <summary>
/// Door sensor.
/// </summary>
public sealed class DoorSensorDevice : Device {

    internal DoorSensorDevice(YLDeviceInformation deviceInformation)
        : base(deviceInformation) {
    }


    /// <summary>
    /// Gets state of door.
    /// </summary>
    public DoorState? DoorState { get; private set; }


    #region Updates

    /// <summary>
    /// Updates device from YoLink message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public override bool ProcessYLStateUpdate(MqttMessage message) {
        var anyUpdate = false;
        ProcessYLStateUpdate(message, ref anyUpdate);
        return anyUpdate;
    }

    /// <summary>
    /// Updates device from YoLink message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    /// <param name="anyUpdate">If true, an update has been made</param>
    protected override void ProcessYLStateUpdate(MqttMessage message, ref bool anyUpdate) {
        var jsonDocument = message.PayloadAsJsonDocument;
        if (jsonDocument is null) { return; }

        if ("report".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");
            if ("DoorSensor.setState".Equals(jsonEvent)) {
                var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state", "state");
                var newState = jsonState switch {
                    "open" => LocalHub2Mqtt.DoorState.Open,
                    "closed" => LocalHub2Mqtt.DoorState.Closed,
                    _ => default(DoorState?),
                };
                if ((newState is not null) && (DoorState != newState)) {
                    DoorState = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(DoorSensorDevice)} {this}: YL report updated state to {DoorState}");
                }
            }
        } else if ("response".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if ("DoorSensor.getState".Equals(jsonMethod)) {
                var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state", "state");
                var newState = jsonState switch {
                    "open" => LocalHub2Mqtt.DoorState.Open,
                    "closed" => LocalHub2Mqtt.DoorState.Closed,
                    _ => default(DoorState?),
                };
                if ((newState is not null) && (DoorState != newState)) {
                    DoorState = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(DoorSensorDevice)} {this}: YL response updated state to {DoorState}");
                }
            }
        }

        base.ProcessYLStateUpdate(message, ref anyUpdate);
    }

    /// <summary>
    /// Updates device from HA message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public override bool ProcessHAStateUpdate(MqttMessage message) {
        return false;
    }

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<MqttMessage> ComposeYLStateGetMqttMessage(string netId) {
        return [
            new MqttMessage($"ylsubnet/{netId}/{YLDeviceInformation.ID}/request",
                JsonSerializer.Serialize(new {
                    method = "DoorSensor.getState",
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
        yield return new MqttMessage(
            $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/state/config",
            JsonSerializer.Serialize(new {
                name = "State",
                unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_state",
                state_topic = $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/state",
                device_class = "door",
                payload_on = "OPEN",
                payload_off = "CLOSED",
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
    public override IEnumerable<MqttMessage> ComposeHAStateSetMqttMessage() {
        yield return new MqttMessage(
            $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/state",
            this.DoorState switch {
                LocalHub2Mqtt.DoorState.Closed => "CLOSED",
                LocalHub2Mqtt.DoorState.Open => "OPEN",
                _ => "UNKNOWN",
            }
        );

        foreach (var message in base.ComposeHAStateSetMqttMessage()) { yield return message; }
    }

    #endregion Updates

}
