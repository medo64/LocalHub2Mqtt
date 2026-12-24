namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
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

        var newLoraSignalStrength = JsonHelpers.GetInt32(json, "data", "loraInfo", "signal");
        if (LoraSignalStrength != newLoraSignalStrength) {
            LoraSignalStrength = newLoraSignalStrength;
            Log.Debug($"{nameof(Device)}: {this} signal strength is {LoraSignalStrength}");
        }

        var newLowBatteryAlarm = JsonHelpers.GetBoolean(json, "data", "state", "alarm", "lowBattery");
        if ((newLowBatteryAlarm is not null) && (LowBatteryAlarm != newLowBatteryAlarm)) {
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
    public abstract MqttMessage[] ComposeYLStateUpdateMqttMessage(string netId);

    /// <summary>
    /// Returns MQTT message for Home Assistant device setup.
    /// </summary>
    public abstract MqttMessage[] ComposeHADeviceSetupMqttMessage();

    /// <summary>
    /// Returns MQTT message for Home Assistant state update.
    /// </summary>
    public abstract MqttMessage[] ComposeHAStateUpdateMqttMessage();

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
