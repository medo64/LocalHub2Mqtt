namespace LocalHub2Mqtt;

using System;
using System.Collections;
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

    /// <summary>
    /// Gets if battery level is low.
    /// </summary>
    public bool? LowBatteryAlarm { get; private set; }


    private DateTimeOffset? LastStateUpdateTime;
    /// <summary>
    /// Gets time passed since the last state update.
    /// </summary>
    public TimeSpan LastStateUpdate {
        get { return LastStateUpdateTime is null ? TimeSpan.MaxValue : (DateTimeOffset.UtcNow - LastStateUpdateTime.Value); }
    }


    #region Updates

    /// <summary>
    /// Updates device from YoLink message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public virtual bool ProcessYLStateUpdate(MqttMessage message) {
        var json = message.PayloadAsJsonDocument;
        if (json == null) { return false; }

        var newLoraSignalStrength = JsonHelpers.GetInt32(json, "data", "state", "loraInfo", "signal");
        if (newLoraSignalStrength != null) {
            LoraSignalStrength = newLoraSignalStrength;
            Log.Debug($"{nameof(Device)}: {this} signal strength is {LoraSignalStrength}");
        }

        var newBatteryLevel = JsonHelpers.GetInt32(json, "data", "state", "battery");
        if (newBatteryLevel is not null) {
            BatteryPercent = newBatteryLevel * 25;
            Log.Debug($"{nameof(Device)}: {this} battery is at {BatteryPercent}%");
        }

        var newLowBatteryAlarm = JsonHelpers.GetBoolean(json, "data", "state", "alarm", "lowBattery");
        if (newLowBatteryAlarm is not null) {
            LowBatteryAlarm = newLowBatteryAlarm;
            Log.Debug($"{nameof(Device)}: {this} low battery alarm is {LowBatteryAlarm}");
        }

        LastStateUpdateTime = DateTimeOffset.UtcNow;
        YLStateUpdated?.Invoke(EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public abstract IEnumerable<MqttMessage> ComposeYLStateUpdateMqttMessage(string netId);

    /// <summary>
    /// Returns MQTT message for Home Assistant device setup.
    /// </summary>
    public virtual IEnumerable<MqttMessage> ComposeHADeviceSetupMqttMessage() {
        yield return new MqttMessage(
            $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/signal_strength/config",
            JsonSerializer.Serialize(new {
                name = "Signal Strength",
                unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_signal_strength",
                state_topic = $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/signal_strength",
                entity_category = "diagnostic",
                device_class = "signal_strength",
                state_class = "measurement",
                unit_of_measurement = "dBm",
                device = new {
                    identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                    name = HADeviceInformation.Name,
                    manufacturer = HADeviceInformation.Manufacturer,
                    model = HADeviceInformation.Model,
                }
            })
        );

        if (YLDeviceInformation.HasBattery == true) {
            yield return new MqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/battery/config",
                JsonSerializer.Serialize(new {
                    name = "Battery",
                    unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_battery",
                    state_topic = $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/battery",
                    entity_category = "diagnostic",
                    device_class = "battery",
                    state_class = "measurement",
                    unit_of_measurement = "%",
                    device = new {
                        identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                        name = HADeviceInformation.Name,
                        manufacturer = HADeviceInformation.Manufacturer,
                        model = HADeviceInformation.Model,
                    }
                })
            );
            yield return new MqttMessage(
                $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/battery_low/config",
                JsonSerializer.Serialize(new {
                    name = "Battery",
                    unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_battery_low",
                    state_topic = $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/battery_low",
                    entity_category = "diagnostic",
                    device_class = "battery",
                    payload_on = "ON",
                    payload_off = "OFF",
                    icon = "mdi:battery-alert",
                    device = new {
                        identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                        name = HADeviceInformation.Name,
                        manufacturer = HADeviceInformation.Manufacturer,
                        model = HADeviceInformation.Model,
                    }
                })
            );
        }
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant state update.
    /// </summary>
    public virtual IEnumerable<MqttMessage> ComposeHAStateUpdateMqttMessage() {
        if (LoraSignalStrength is not null) {
            yield return new MqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/signal_strength",
                LoraSignalStrength.Value.ToString("0", CultureInfo.InvariantCulture)
            );
        }

        if (YLDeviceInformation.HasBattery == true) {
            if (BatteryPercent != null) {
                yield return new MqttMessage(
                    $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/battery",
                    BatteryPercent.Value.ToString("0", CultureInfo.InvariantCulture)
                );
            }
            if (LowBatteryAlarm != null) {
                yield return new MqttMessage(
                    $"homeassistant/binary_sensor/{HADeviceInformation.UniqueIdentifierBase}/battery_low",
                    LowBatteryAlarm.Value ? "ON" : "OFF"
                );
            }
        }
    }

    /// <summary>
    /// Raised when value updates (even if value is not changed).
    /// </summary>
    public event Action<EventArgs>? YLStateUpdated;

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
            "DoorSensor" => new DoorSensorDevice(deviceInformation),
            "Switch" => new SwitchDevice(deviceInformation),
            "THSensor" => new YoLinkTHSensorDevice(deviceInformation),
            _ => new UnknownDevice(deviceInformation),
        };
    }

}
