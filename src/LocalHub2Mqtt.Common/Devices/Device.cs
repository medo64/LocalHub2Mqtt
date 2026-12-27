namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Serilog;

[DebuggerDisplay("{YLDeviceInformation.ID} {YLDeviceInformation.Name} ({YLDeviceInformation.Type})")]
/// <summary>
/// Base device class.
/// </summary>
public abstract class Device {

    /// <summary>
    /// Create new instance.
    /// </summary>
    internal protected Device(YLDeviceInformation deviceInformation) {
        YLDeviceInformation = deviceInformation;
        HADeviceInformation = new HADeviceInformation(deviceInformation);
    }


    /// <summary>
    /// Gets YoLink device information.
    /// </summary>
    public YLDeviceInformation YLDeviceInformation { get; }

    /// <summary>
    /// Gets Home Assistant device information.
    /// </summary>
    public HADeviceInformation HADeviceInformation { get; }

    /// <summary>
    /// Gets device ID.
    /// </summary>
    public string ID { get { return YLDeviceInformation.ID; } }


    /// <summary>
    /// Gets signal strength.
    /// </summary>
    public int? LoraSignalStrength { get; private set; }

    /// <summary>
    /// Gets battery level.
    /// </summary>
    public int? BatteryPercent { get; private set; }
    private bool BatteryPercentSetup = false;

    /// <summary>
    /// Gets if battery level is low.
    /// </summary>
    public bool? LowBatteryAlarm { get; private set; }
    private bool LowBatteryAlarmSetup = false;


    private DateTimeOffset? LastYLStateUpdateTime;
    /// <summary>
    /// Gets time passed since the last YL state update.
    /// </summary>
    public TimeSpan LastYLStateUpdate {
        get { return LastYLStateUpdateTime is null ? TimeSpan.MaxValue : (DateTimeOffset.UtcNow - LastYLStateUpdateTime.Value); }
    }

    private DateTimeOffset? LastHAStateUpdateTime;
    /// <summary>
    /// Gets time passed since the last HA state update.
    /// </summary>
    public TimeSpan LastHAStateUpdate {
        get { return LastHAStateUpdateTime is null ? TimeSpan.MaxValue : (DateTimeOffset.UtcNow - LastHAStateUpdateTime.Value); }
    }

    /// <summary>
    /// Marks device as updated on HA (needed for refreshing so HA device doesn't go into inactive).
    /// </summary>
    public void RefreshLastHAStateUpdate() {
        LastHAStateUpdateTime = DateTimeOffset.UtcNow;
    }


    #region Updates

    /// <summary>
    /// Updates device from YoLink message.
    /// Will return any HA message that needs to be sent.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public abstract IEnumerable<HAMqttMessage> ProcessYLStateUpdate(YLMqttMessage message);

    /// <summary>
    /// Updates device from YoLink message.
    /// Will return any HA message that needs to be sent.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    /// <param name="anyUpdate">If true, an update has been made</param>
    protected virtual IEnumerable<HAMqttMessage> ProcessYLStateUpdate(YLMqttMessage message, bool anyUpdate) {
        var json = message.PayloadAsJsonDocument;
        if (json == null) { return []; }

        if ("report".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var newLoraSignalStrength = JsonHelpers.GetInt32(json, "data", "loraInfo", "signal") ?? JsonHelpers.GetInt32(json, "data", "state", "loraInfo", "signal");
            if ((newLoraSignalStrength != null) && (LoraSignalStrength != newLoraSignalStrength)) {
                LoraSignalStrength = newLoraSignalStrength;
                anyUpdate = true;
                Log.Debug($"{nameof(Device)}: {this} YL report updated signal strength to {LoraSignalStrength} dBm");
            }
            var newBatteryLevel = JsonHelpers.GetInt32(json, "data", "state", "battery");
            var newBatteryPercent = newBatteryLevel * 25;
            if ((newBatteryPercent is not null) && (BatteryPercent != newBatteryPercent)) {
                BatteryPercent = newBatteryPercent;
                anyUpdate = true;
                Log.Debug($"{nameof(Device)}: {this} YL report updated battery to {BatteryPercent}%");
            }
            var newLowBatteryAlarm = JsonHelpers.GetBoolean(json, "data", "state", "alarm", "lowBattery");
            if ((newLowBatteryAlarm is not null) && (LowBatteryAlarm != newLowBatteryAlarm)) {
                LowBatteryAlarm = newLowBatteryAlarm;
                anyUpdate = true;
                Log.Debug($"{nameof(Device)}: {this} YL report updated low battery alarm to {LowBatteryAlarm}");
            }
        } else if ("response".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var newLoraSignalStrength = JsonHelpers.GetInt32(json, "data", "state", "loraInfo", "signal");
            if ((newLoraSignalStrength != null) && (LoraSignalStrength != newLoraSignalStrength)) {
                LoraSignalStrength = newLoraSignalStrength;
                anyUpdate = true;
                Log.Debug($"{nameof(Device)}: {this} YL response updated signal strength to {LoraSignalStrength} dBm");
            }
            var newBatteryLevel = JsonHelpers.GetInt32(json, "data", "state", "battery");
            var newBatteryPercent = newBatteryLevel * 25;
            if ((newBatteryPercent is not null) && (BatteryPercent != newBatteryPercent)) {
                BatteryPercent = newBatteryPercent;
                anyUpdate = true;
                Log.Debug($"{nameof(Device)}: {this} YL response updated battery to {BatteryPercent}%");
            }
            var newLowBatteryAlarm = JsonHelpers.GetBoolean(json, "data", "state", "alarm", "lowBattery");
            if ((newLowBatteryAlarm is not null) && (LowBatteryAlarm != newLowBatteryAlarm)) {
                LowBatteryAlarm = newLowBatteryAlarm;
                anyUpdate = true;
                Log.Debug($"{nameof(Device)}: {this} YL response updated low battery alarm to {LowBatteryAlarm}");
            }
        }

        LastYLStateUpdateTime = DateTimeOffset.UtcNow;
        if (anyUpdate) { YLStateUpdated?.Invoke(EventArgs.Empty); }

        return [];
    }

    /// <summary>
    /// Updates device from HA message.
    /// Will return any YoLink message that needs to be sent.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public abstract IEnumerable<YLMqttMessage> ProcessHAStateUpdate(HAMqttMessage message);

    /// <summary>
    /// Updates device from YoLink message.
    /// Will return any YoLink message that needs to be sent.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    /// <param name="anyUpdate">If true, an update has been made</param>
    protected virtual IEnumerable<YLMqttMessage> ProcessHAStateUpdate(HAMqttMessage message, bool anyUpdate) {
        LastHAStateUpdateTime = DateTimeOffset.UtcNow;
        if (anyUpdate) { HAStateUpdated?.Invoke(EventArgs.Empty); }

        return [];
    }

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public abstract IEnumerable<YLMqttMessage> ComposeYLStateGetMqttMessage(string netId);

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public abstract IEnumerable<YLMqttMessage> ComposeYLStateSetMqttMessage(string netId);

    /// <summary>
    /// Returns MQTT message for Home Assistant device setup.
    /// </summary>
    public virtual IEnumerable<HAMqttMessage> ComposeHADeviceSetupMqttMessage() {
        yield return new HAMqttMessage(
            $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/signal_strength/config",
            JsonSerializer.Serialize(new {
                name = "Signal Strength",
                unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_signal_strength",
                state_topic = $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/signal_strength",
                entity_category = "diagnostic",
                device_class = "signal_strength",
                state_class = "measurement",
                unit_of_measurement = "dBm",
                expire_after = Settings.HAExpireAfter,
                device = new {
                    identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                    name = HADeviceInformation.Name,
                    manufacturer = HADeviceInformation.Manufacturer,
                    model = HADeviceInformation.Model,
                }
            })
        );
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant state update.
    /// </summary>
    public virtual IEnumerable<HAMqttMessage> ComposeHAStateSetMqttMessage() {
        if (LoraSignalStrength is not null) {
            yield return new HAMqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/signal_strength",
                LoraSignalStrength.Value.ToString("0", CultureInfo.InvariantCulture)
            );
        }

        if ((BatteryPercent is not null) && !BatteryPercentSetup) {
            yield return new HAMqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/battery/config",
                JsonSerializer.Serialize(new {
                    name = "Battery",
                    unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_battery",
                    state_topic = $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/battery",
                    entity_category = "diagnostic",
                    device_class = "battery",
                    state_class = "measurement",
                    unit_of_measurement = "%",
                    expire_after = Settings.HAExpireAfter,
                    device = new {
                        identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                        name = HADeviceInformation.Name,
                        manufacturer = HADeviceInformation.Manufacturer,
                        model = HADeviceInformation.Model,
                    }
                })
            );
            BatteryPercentSetup = true;
        }

        if ((LowBatteryAlarm is not null) && !LowBatteryAlarmSetup) {
            yield return new HAMqttMessage(
                $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/battery_low/config",
                JsonSerializer.Serialize(new {
                    name = "Battery",
                    unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_battery_low",
                    state_topic = $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/battery_low",
                    entity_category = "diagnostic",
                    device_class = "battery",
                    payload_off = "NORMAL",
                    payload_on = "LOW",
                    icon = "mdi:battery-alert",
                    expire_after = Settings.HAExpireAfter,
                    device = new {
                        identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                        name = HADeviceInformation.Name,
                        manufacturer = HADeviceInformation.Manufacturer,
                        model = HADeviceInformation.Model,
                    }
                })
            );
            LowBatteryAlarmSetup = true;
        }


        if (BatteryPercent is not null) {
            yield return new HAMqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/battery",
                BatteryPercent.Value.ToString("0", CultureInfo.InvariantCulture)
            );
        }

        if (LowBatteryAlarm is not null) {
            yield return new HAMqttMessage(
                $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/battery_low",
                LowBatteryAlarm.Value ? "LOW" : "NORMAL"
            );
        } else if (BatteryPercent is not null) {
            yield return new HAMqttMessage(
                $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/battery_low",
                BatteryPercent == 0 ? "LOW" : "NORMAL"
            );
        }
    }

    /// <summary>
    /// Raised when value updates (even if value is not changed).
    /// </summary>
    public event Action<EventArgs>? YLStateUpdated;

    /// <summary>
    /// Raised when value updates (even if value is not changed).
    /// </summary>
    public event Action<EventArgs>? HAStateUpdated;

    #endregion Updates

    /// <summary>
    /// Returns string representation.
    /// Used just for nicer logging.
    /// </summary>
    public override string ToString() {
        return $"{YLDeviceInformation.ID} {YLDeviceInformation.Name} ({YLDeviceInformation.Type})";
    }


    /// <summary>
    /// Creates a device class.
    /// </summary>
    /// <param name="deviceInformation">YoLink device information.</param>
    /// <param name="ylDeviceType">YoLink device type.</param>
    /// <param name="ylDeviceName">YoLink device name.</param>
    /// <param name="ylDeviceToken">YoLink device token.</param>
    public static Device Create(YLDeviceInformation deviceInformation) {
        return deviceInformation.Type switch {
            "Dimmer" => new DimmerDevice(deviceInformation),
            "DoorSensor" => new DoorSensorDevice(deviceInformation),
            "LeakSensor" => new LeakSensorDevice(deviceInformation),
            "MotionSensor" => new MotionSensorDevice(deviceInformation),
            "Outlet" => new OutletDevice(deviceInformation),
            "Switch" => new SwitchDevice(deviceInformation),
            "THSensor" => new YoLinkTHSensorDevice(deviceInformation),
            "VibrationSensor" => new VibrationSensorDevice(deviceInformation),
            _ => new UnknownDevice(deviceInformation),
        };
    }

}
