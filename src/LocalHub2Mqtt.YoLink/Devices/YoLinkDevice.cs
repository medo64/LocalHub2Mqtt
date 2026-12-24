namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;

[DebuggerDisplay("{Information.DeviceId} {Information.Name} ({Information.Type})")]
/// <summary>
/// Base device class.
/// </summary>
public abstract class YoLinkDevice {

    /// <summary>
    /// Create new instance.
    /// </summary>
    /// <param name="information">Device information.</param>
    internal YoLinkDevice(YoLinkDeviceInformation information) {
        Information = information;
    }


    /// <summary>
    /// Gets device information
    /// </summary>
    internal YoLinkDeviceInformation Information { get; private set; }


    /// <summary>
    /// Gets device ID.
    /// </summary>
    public string DeviceId { get { return Information.DeviceId; } }

    /// <summary>
    /// Gets device name.
    /// </summary>
    public string DeviceName { get { return Information.Name; } }

    /// <summary>
    /// Gets device type.
    /// </summary>
    public string DeviceType { get { return Information.Type; } }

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

    /// <summary>
    /// Updates device information.
    /// </summary>
    /// <param name="information">Device information.</param>
    internal bool UpdateInformation(YoLinkDeviceInformation information) {
        if (!Information.Equals(information)) {
            Information = information;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Updates device infomation.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    internal virtual bool UpdateState(YoLinkMqttMessageEventArgs message) {
        if (message.PayloadAsJsonDocument is null) { return false; }

        var newLoraSignalStrength = JsonHelpers.GetInt32(message.PayloadAsJsonDocument, "data", "loraInfo", "signal");
        if (LoraSignalStrength != newLoraSignalStrength) {
            LoraSignalStrength = newLoraSignalStrength;
            Log.Debug($"Device {Information.DeviceId} signal strength is {LoraSignalStrength}");
        }

        var newLowBatteryAlarm = JsonHelpers.GetBoolean(message.PayloadAsJsonDocument, "data", "state", "alarm", "lowBattery");
        if ((newLowBatteryAlarm is not null) && (LowBatteryAlarm != newLowBatteryAlarm)) {
            LowBatteryAlarm = newLowBatteryAlarm;
            Log.Debug($"Device {Information.DeviceId} low battery alarm is {LowBatteryAlarm}");
        }

        LastStateUpdateTime = DateTimeOffset.UtcNow;
        return true;
    }

    /// <summary>
    /// Creates a device class.
    /// </summary>
    /// <param name="information">Device information.</param>
    /// <returns></returns>
    internal static YoLinkDevice Create(YoLinkDeviceInformation information) {
        return information.Type switch {
            "DoorSensor" => new YoLinkDoorSensorDevice(information),
            "Switch" => new YoLinkSwitchDevice(information),
            "THSensor" => new YoLinkTHSensorDevice(information),
            _ => new YoLinkUnknownDevice(information),
        };
    }

    /// <summary>
    /// Returns JSON payload for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    internal abstract MqttMessage? GetStateUpdateMqttMessage(string netId);

    /// <summary>
    /// Returns string representation.
    /// </summary>
    public override string ToString() {
        return Information.DeviceId + " " + Information.Name + " (" + Information.Type + ")";
    }

}
