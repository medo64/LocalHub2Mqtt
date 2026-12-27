namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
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
    public SwitchState? State { get; private set; }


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
        if (jsonDocument is null) { yield break; }

        if ("report".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");
            if ("Switch.setState".Equals(jsonEvent, StringComparison.Ordinal)) {
                var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state");
                var newState = jsonState switch {
                    "open" => SwitchState.On,
                    "closed" => SwitchState.Off,
                    _ => default(SwitchState?),
                };
                if ((newState is not null) && (State != newState)) {
                    State = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(SwitchDevice)} {this}: YL report updated state to {State}");
                }
            } else if ("Switch.DevEvent".Equals(jsonEvent, StringComparison.Ordinal)) {
                var keymask = JsonHelpers.GetInt32(jsonDocument, "data", "event", "keyMask");
                var type = JsonHelpers.GetString(jsonDocument, "data", "event", "type");
                if ((keymask is not null) && !string.IsNullOrEmpty(type)) {
                    bool? isLong = null;
                    if ("Press".Equals(type, StringComparison.Ordinal)) {
                        isLong = false;
                    } else if ("LongPress".Equals(type, StringComparison.Ordinal)) {
                        isLong = true;
                    }
                    if ((keymask is 1 or 2) && (isLong is not null)) {
                        yield return new HAMqttMessage(
                            $"homeassistant/{HADeviceInformation.UniqueIdentifierBase}/button",
                            "BUTTON_" + keymask.Value.ToString(CultureInfo.InvariantCulture) + (isLong.Value ? "_LONG" : "_SHORT")
                        );
                    }
                }
            }
        } else if ("response".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if ("Switch.getState".Equals(jsonMethod)) {
                var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state");
                var newState = jsonState switch {
                    "open" => SwitchState.On,
                    "closed" => SwitchState.Off,
                    _ => default(SwitchState?),
                };
                if ((newState is not null) && (State != newState)) {
                    State = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(SwitchDevice)} {this}: YL response updated state to {State}");
                }
            }
        }

        foreach (var entry in base.ProcessYLStateUpdate(message, anyUpdate)) {
            yield return entry;
        }
    }


    /// <summary>
    /// Updates device from HA message.
    /// Will return any YoLink message that needs to be sent.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public override IEnumerable<YLMqttMessage> ProcessHAStateUpdate(HAMqttMessage message) {
        return ProcessHAStateUpdate(message, anyUpdate: false);
    }

    /// <summary>
    /// Updates device from HA message.
    /// Will return any YoLink message that needs to be sent.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    /// <param name="anyUpdate">If true, an update has been made</param>
    protected override IEnumerable<YLMqttMessage> ProcessHAStateUpdate(HAMqttMessage message, bool anyUpdate) {
        if ("set".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var newState = message.Payload switch {
                "OFF" => SwitchState.Off,
                "ON" => SwitchState.On,
                _ => default(SwitchState?),
            };
            if ((newState is not null) && (State != newState)) {
                State = newState;
                anyUpdate = true;
                Log.Information($"{nameof(SwitchDevice)} {this}: HA updated state to {State}");
            }
        }

        return base.ProcessHAStateUpdate(message, anyUpdate);
    }

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<YLMqttMessage> ComposeYLStateGetMqttMessage(string netId) {
        return [
            new YLMqttMessage($"ylsubnet/{netId}/{YLDeviceInformation.ID}/request",
                JsonSerializer.Serialize(new {
                    method = "Switch.getState",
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
        if (State is not null) {
            yield return new YLMqttMessage($"ylsubnet/{netId}/{YLDeviceInformation.ID}/request",
                JsonSerializer.Serialize(new {
                    method = "Switch.setState",
                    targetDevice = YLDeviceInformation.ID,
                    token = YLDeviceInformation.Token,
                    @params = new {
                        state = (State.Value == SwitchState.On) ? "open" : "close"
                    }
                })
            );
        }
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant device setup.
    /// </summary>
    public override IEnumerable<HAMqttMessage> ComposeHADeviceSetupMqttMessage() {
        yield return new HAMqttMessage(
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
                optimistic = Settings.HAOptimisticUpdates,
                expire_after = Settings.HAExpireAfter,
                device = new {
                    identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                    name = HADeviceInformation.Name,
                    manufacturer = HADeviceInformation.Manufacturer,
                    model = HADeviceInformation.Model,
                }
            })
        );

        yield return new HAMqttMessage(
            $"homeassistant/device_automation/{HADeviceInformation.UniqueIdentifierBase}/button1/config",
            JsonSerializer.Serialize(new {
                automation_type = "trigger",
                platform = "device_automation",
                type = "button_short_press",
                subtype = "button_1",
                topic = $"homeassistant/{HADeviceInformation.UniqueIdentifierBase}/button",
                payload = "BUTTON_1_SHORT",
                device = new {
                    identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                    name = HADeviceInformation.Name,
                    manufacturer = HADeviceInformation.Manufacturer,
                    model = HADeviceInformation.Model,
                }
            })
        );

        yield return new HAMqttMessage(
            $"homeassistant/device_automation/{HADeviceInformation.UniqueIdentifierBase}/button2/config",
            JsonSerializer.Serialize(new {
                automation_type = "trigger",
                platform = "device_automation",
                type = "button_short_press",
                subtype = "button_2",
                topic = $"homeassistant/{HADeviceInformation.UniqueIdentifierBase}/button",
                payload = "BUTTON_2_SHORT",
                device = new {
                    identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                    name = HADeviceInformation.Name,
                    manufacturer = HADeviceInformation.Manufacturer,
                    model = HADeviceInformation.Model,
                }
            })
        );

        yield return new HAMqttMessage(
            $"homeassistant/device_automation/{HADeviceInformation.UniqueIdentifierBase}/button1long/config",
            JsonSerializer.Serialize(new {
                automation_type = "trigger",
                platform = "device_automation",
                type = "button_long_press",
                subtype = "button_1",
                topic = $"homeassistant/{HADeviceInformation.UniqueIdentifierBase}/button",
                payload = "BUTTON_1_LONG",
                device = new {
                    identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                    name = HADeviceInformation.Name,
                    manufacturer = HADeviceInformation.Manufacturer,
                    model = HADeviceInformation.Model,
                }
            })
        );

        yield return new HAMqttMessage(
            $"homeassistant/device_automation/{HADeviceInformation.UniqueIdentifierBase}/button2long/config",
            JsonSerializer.Serialize(new {
                automation_type = "trigger",
                platform = "device_automation",
                type = "button_long_press",
                subtype = "button_2",
                topic = $"homeassistant/{HADeviceInformation.UniqueIdentifierBase}/button",
                payload = "BUTTON_2_LONG",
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
                $"homeassistant/light/{HADeviceInformation.UniqueIdentifierBase}/state",
                State switch {
                    SwitchState.On => "ON",
                    SwitchState.Off => "OFF",
                    _ => "",
                }
            );
        }

        foreach (var message in base.ComposeHAStateSetMqttMessage()) { yield return message; }
    }

    #endregion Updates

}
