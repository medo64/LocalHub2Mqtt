namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Text.Json;
using LocalHub2Mqtt;
using Serilog;

/// <summary>
/// Switch device.
/// https://doc.yosmart.com/docs/yolinkapi/Switch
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
            if ("Switch.setState".Equals(jsonEvent)) {
                var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state");
                var newState = jsonState switch {
                    "open" => LocalHub2Mqtt.SwitchState.On,
                    "closed" => LocalHub2Mqtt.SwitchState.Off,
                    _ => default(SwitchState?),
                };
                if ((newState is not null) && (SwitchState != newState)) {
                    SwitchState = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(SwitchDevice)} {this}: YL report updated state to {SwitchState}");
                }
            }
        } else if ("response".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if ("Switch.getState".Equals(jsonMethod)) {
                var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state");
                var newState = jsonState switch {
                    "open" => LocalHub2Mqtt.SwitchState.On,
                    "closed" => LocalHub2Mqtt.SwitchState.Off,
                    _ => default(SwitchState?),
                };
                if ((newState is not null) && (SwitchState != newState)) {
                    SwitchState = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(SwitchDevice)} {this}: YL response updated state to {SwitchState}");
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
        var anyUpdate = false;
        ProcessHAStateUpdate(message, ref anyUpdate);
        return anyUpdate;
    }

    /// <summary>
    /// Updates device from HA message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    /// <param name="anyUpdate">If true, an update has been made</param>
    protected override void ProcessHAStateUpdate(MqttMessage message, ref bool anyUpdate) {
        if ("set".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var newState = message.Payload switch {
                "OFF" => LocalHub2Mqtt.SwitchState.Off,
                "ON" => LocalHub2Mqtt.SwitchState.On,
                _ => default(LocalHub2Mqtt.SwitchState?),
            };
            if ((newState is not null) && (SwitchState != newState)) {
                SwitchState = newState;
                anyUpdate = true;
                Log.Information($"{nameof(SwitchDevice)} {this}: HA updated state to {SwitchState}");
            }
        }

        base.ProcessHAStateUpdate(message, ref anyUpdate);
    }

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<MqttMessage> ComposeYLStateGetMqttMessage(string netId) {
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
    /// Returns MQTT message for state set.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<MqttMessage> ComposeYLStateSetMqttMessage(string netId) {
        if (SwitchState is not null) {
            yield return new MqttMessage($"ylsubnet/{netId}/{YLDeviceInformation.ID}/request",
                JsonSerializer.Serialize(new {
                    method = "Switch.setState",
                    targetDevice = YLDeviceInformation.ID,
                    token = YLDeviceInformation.Token,
                    @params = new {
                        state = (SwitchState.Value == LocalHub2Mqtt.SwitchState.On) ? "open" : "close"
                    }
                })
            );
        }
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant device setup.
    /// </summary>
    public override IEnumerable<MqttMessage> ComposeHADeviceSetupMqttMessage() {
        yield return new MqttMessage(
            $"homeassistant/light/{HADeviceInformation.UniqueIdentifierBase}/state/config",
            JsonSerializer.Serialize(new {
                name = "State",
                unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_state",
                state_topic = $"homeassistant/light/{HADeviceInformation.UniqueIdentifierBase}/state",
                command_topic = $"homeassistant/light/{HADeviceInformation.UniqueIdentifierBase}/state/set",
                device_class = "light",
                payload_on = "ON",
                payload_off = "OFF",
                state_on = "ON",
                state_off = "OFF",
                optimistic= true,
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
        Log.Information($"{nameof(SwitchDevice)} {this}: HA requesting state update to {SwitchState}");
        yield return new MqttMessage(
            $"homeassistant/light/{HADeviceInformation.UniqueIdentifierBase}/state",
            this.SwitchState switch {
                LocalHub2Mqtt.SwitchState.On => "ON",
                LocalHub2Mqtt.SwitchState.Off => "OFF",
                _ => "UNKNOWN",
            }
        );

        foreach (var message in base.ComposeHAStateSetMqttMessage()) { yield return message; }
    }

    #endregion Updates

}
