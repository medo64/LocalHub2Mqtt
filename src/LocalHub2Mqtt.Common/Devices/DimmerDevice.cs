namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Serilog;

/// <summary>
/// Dimmer device.
/// https://doc.yosmart.com/docs/yolinkapi/Dimmer
/// </summary>
public sealed class DimmerDevice : Device {

    internal DimmerDevice(YLDeviceInformation information)
        : base(information) {
    }


    /// <summary>
    /// Gets switch state.
    /// </summary>
    public SwitchState? State { get; private set; }

    /// <summary>
    /// Gets brightness.
    /// </summary>
    public int? Brightness { get; private set; }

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
            var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");
            if ("Dimmer.setState".Equals(jsonEvent, StringComparison.Ordinal)) {
                var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state");
                var newState = jsonState switch {
                    "open" => SwitchState.On,
                    "closed" => SwitchState.Off,
                    _ => default(SwitchState?),
                };
                if ((newState is not null) && (State != newState)) {
                    State = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(DimmerDevice)} {this}: YL report updated state to {State}");
                }
                var newBrightness = JsonHelpers.GetInt32(jsonDocument, "data", "brightness");
                if ((newBrightness is not null) && (Brightness != newBrightness)) {
                    Brightness = newBrightness;
                    anyUpdate = true;
                    Log.Debug($"{nameof(Device)}: {this} YL report updated brightness to {Brightness} W");
                }
            }
        } else if ("response".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if ("Dimmer.getState".Equals(jsonMethod)) {
                var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state");
                var newState = jsonState switch {
                    "open" => SwitchState.On,
                    "closed" => SwitchState.Off,
                    _ => default(SwitchState?),
                };
                if ((newState is not null) && (State != newState)) {
                    State = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(DimmerDevice)} {this}: YL response updated state to {State}");
                }
                var newBrightness = JsonHelpers.GetInt32(jsonDocument, "data", "brightness");
                if ((newBrightness is not null) && (Brightness != newBrightness)) {
                    Brightness = newBrightness;
                    anyUpdate = true;
                    Log.Debug($"{nameof(Device)}: {this} YL report updated brightness to {Brightness} W");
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
        return ProcessHAStateUpdate(message, anyUpdate: false);
    }

    /// <summary>
    /// Updates device from HA message.
    /// Will return any YoLink message that needs to be sent.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    /// <param name="anyUpdate">If true, an update has been made</param>
    protected override IEnumerable<YLMqttMessage> ProcessHAStateUpdate(HAMqttMessage message, bool anyUpdate) {
        if (message.Topic.EndsWith("/state/set", StringComparison.Ordinal)) {
            var newState = message.Payload switch {
                "OFF" => SwitchState.Off,
                "ON" => SwitchState.On,
                _ => default(SwitchState?),
            };
            if (newState is not null) {
                RefreshLastHAStateUpdate();  // to postpone refresh until the next interval
                Log.Information($"{nameof(DimmerDevice)} {this}: HA updated state to {newState}");
                yield return new YLMqttMessage($"ylsubnet/{YLDeviceInformation.NetId}/{YLDeviceInformation.ID}/request",
                    JsonSerializer.Serialize(new {
                        method = "Dimmer.setState",
                        targetDevice = YLDeviceInformation.ID,
                        token = YLDeviceInformation.Token,
                        @params = new {
                            state = (newState.Value == SwitchState.On) ? "open" : "close"
                        }
                    })
                );
            }
        } else if (message.Topic.EndsWith("/brightness/set", StringComparison.Ordinal)) {
            if (int.TryParse(message.Payload, NumberStyles.Integer, CultureInfo.InvariantCulture, out var newBrightness)) {
                RefreshLastHAStateUpdate();  // to postpone refresh until the next interval
                Log.Information($"{nameof(DimmerDevice)} {this}: HA updated brightness to {newBrightness}");
                yield return new YLMqttMessage($"ylsubnet/{YLDeviceInformation.NetId}/{YLDeviceInformation.ID}/request",
                    JsonSerializer.Serialize(new {
                        method = "Dimmer.setState",
                        targetDevice = YLDeviceInformation.ID,
                        token = YLDeviceInformation.Token,
                        @params = new {
                            state = "open",
                            brightness = newBrightness.ToString(CultureInfo.InvariantCulture)
                        }
                    })
                );
            }
        }

        foreach (var entry in base.ProcessHAStateUpdate(message, anyUpdate)) { yield return entry; }
    }

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<YLMqttMessage> ComposeYLStateGetMqttMessage(string netId) {
        return [
            new YLMqttMessage($"ylsubnet/{netId}/{YLDeviceInformation.ID}/request",
                JsonSerializer.Serialize(new {
                    method = "Dimmer.getState",
                    targetDevice = YLDeviceInformation.ID,
                    token = YLDeviceInformation.Token,
                })
            )
        ];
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
                brightness_command_topic = $"homeassistant/light/{HADeviceInformation.UniqueIdentifierBase}/brightness/set",
                brightness_state_topic = $"homeassistant/light/{HADeviceInformation.UniqueIdentifierBase}/brightness",
                brightness_scale = 100,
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

        foreach (var message in base.ComposeHADeviceSetupMqttMessage()) { yield return message; }
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant state update.
    /// </summary>
    public override IEnumerable<HAMqttMessage> ComposeHAStateSetMqttMessage() {
        if (State is not null) {
            Log.Debug($"{nameof(DimmerDevice)} {this}: HA requesting state update to {State}");
            yield return new HAMqttMessage(
                $"homeassistant/light/{HADeviceInformation.UniqueIdentifierBase}/state",
                State switch {
                    SwitchState.On => "ON",
                    SwitchState.Off => "OFF",
                    _ => "",
                }
            );
        }

        if (Brightness is not null) {
            Log.Debug($"{nameof(DimmerDevice)} {this}: HA requesting brightness update to {Brightness}");
            yield return new HAMqttMessage(
                $"homeassistant/light/{HADeviceInformation.UniqueIdentifierBase}/brightness",
                Brightness.Value.ToString(CultureInfo.InvariantCulture)
            );
        }

        foreach (var message in base.ComposeHAStateSetMqttMessage()) { yield return message; }
    }

    #endregion Updates

}
