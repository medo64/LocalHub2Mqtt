namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Serilog;

/// <summary>
/// Outlet device.
/// https://doc.yosmart.com/docs/yolinkapi/Outlet
/// </summary>
public sealed class OutletDevice : Device {

    internal OutletDevice(YLDeviceInformation information)
        : base(information) {
    }


    /// <summary>
    /// Gets outlet state.
    /// </summary>
    public OutletState? State { get; private set; }

    /// <summary>
    /// Gets power usage.
    /// </summary>
    public double? Power { get; private set; }
    private bool PowerSetup = false;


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
            if ("Outlet.setState".Equals(jsonEvent, StringComparison.Ordinal)) {
                var newState = JsonHelpers.GetString(jsonDocument, "data", "state") switch {
                    "open" => OutletState.On,
                    "closed" => OutletState.Off,
                    _ => default(OutletState?),
                };
                if ((newState is not null) && (State != newState)) {
                    State = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(OutletDevice)} {this}: YL report updated state to {State}");
                }
                var newPowerLevel = JsonHelpers.GetInt32(jsonDocument, "data", "power");
                var newPower = newPowerLevel / 10.0;
                if ((newPower is not null) && (Power != newPower)) {
                    Power = newPower;
                    anyUpdate = true;
                    Log.Debug($"{nameof(Device)}: {this} YL report updated power to {Power} W");
                }
            }
        } else if ("response".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if ("Outlet.getState".Equals(jsonMethod)) {
                var newState = JsonHelpers.GetString(jsonDocument, "data", "state") switch {
                    "open" => OutletState.On,
                    "closed" => OutletState.Off,
                    _ => default(OutletState?),
                };
                if ((newState is not null) && (State != newState)) {
                    State = newState;
                    anyUpdate = true;
                    Log.Information($"{nameof(OutletDevice)} {this}: YL response updated state to {State}");
                }
                var newPowerLevel = JsonHelpers.GetInt32(jsonDocument, "data", "power");
                var newPower = newPowerLevel / 10.0;
                if ((newPower is not null) && (Power != newPower)) {
                    Power = newPower;
                    anyUpdate = true;
                    Log.Debug($"{nameof(Device)}: {this} YL report updated power to {Power} W");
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
        if ("set".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var newState = message.Payload switch {
                "OFF" => OutletState.Off,
                "ON" => OutletState.On,
                _ => default(OutletState?),
            };
            if ((newState is not null) && (State != newState)) {
                State = newState;
                anyUpdate = true;
                Log.Information($"{nameof(OutletDevice)} {this}: HA updated state to {State}");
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
                    method = "Outlet.getState",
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
                    method = "Outlet.setState",
                    targetDevice = YLDeviceInformation.ID,
                    token = YLDeviceInformation.Token,
                    @params = new {
                        state = (State.Value == OutletState.On) ? "open" : "close"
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
            $"homeassistant/switch/{HADeviceInformation.UniqueIdentifierBase}/state/config",
            JsonSerializer.Serialize(new {
                name = "State",
                unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_state",
                state_topic = $"homeassistant/switch/{HADeviceInformation.UniqueIdentifierBase}/state",
                command_topic = $"homeassistant/switch/{HADeviceInformation.UniqueIdentifierBase}/state/set",
                device_class = "outlet",
                icon = "mdi:power-plug",
                payload_off = "OFF",
                payload_on = "ON",
                state_off = "OFF",
                state_on = "ON",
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
            Log.Debug($"{nameof(OutletDevice)} {this}: HA requesting state update to {State}");
            yield return new HAMqttMessage(
                $"homeassistant/switch/{HADeviceInformation.UniqueIdentifierBase}/state",
                State switch {
                    OutletState.On => "ON",
                    OutletState.Off => "OFF",
                    _ => "",
                }
            );
        }

        if ((Power is not null) && !PowerSetup) {
            yield return new HAMqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/power/config",
                JsonSerializer.Serialize(new {
                    name = "Power",
                    unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_power",
                    state_topic = $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/power",
                    device_class = "power",
                    state_class = "measurement",
                    unit_of_measurement = "W",
                    suggested_display_precision = 1,
                    expire_after = Settings.HAExpireAfter,
                    device = new {
                        identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                        name = HADeviceInformation.Name,
                        manufacturer = HADeviceInformation.Manufacturer,
                        model = HADeviceInformation.Model,
                    }
                })
            );
            PowerSetup = true;
        }

        if (Power is not null) {
            yield return new HAMqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/power",
                Power.Value.ToString("0.0", CultureInfo.InvariantCulture)
            );
        }

        foreach (var message in base.ComposeHAStateSetMqttMessage()) { yield return message; }
    }

    #endregion Updates

}
