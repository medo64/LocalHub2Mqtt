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
    /// <param name="netId">Network ID.</param>
    /// <param name="information">Device information.</param>
    protected internal YoLinkDevice(string netId, YoLinkDeviceInformation information) {
        NetId = netId;
        Information = information;
    }


    /// <summary>
    /// Gets network ID.
    /// </summary>
    protected string NetId { get; }

    /// <summary>
    /// Gets device information
    /// </summary>
    protected internal YoLinkDeviceInformation Information { get; private set; }


    /// <summary>
    /// Gets device ID.
    /// </summary>
    public string DeviceId { get { return Information.DeviceId; } }

    /// <summary>
    /// Gets signal strength.
    /// </summary>
    public int? LoraSignalStrength { get; private set; }

    /// <summary>
    /// Gets if device had a state update.
    /// </summary>
    public bool HadStateUpdate { get; private set; }

    /// <summary>
    /// Updates device information.
    /// </summary>
    /// <param name="information">Device information.</param>
    public bool UpdateDevice(YoLinkDeviceInformation information) {
        if (!Information.Equals(information)) {
            Information = information;
            return true;
        }
        return false;
    }

    /// <summary>
    /// Updates device infomation.
    /// </summary>
    /// <param name="topicKind">Update kind.</param>
    /// <param name="jsonDocument">JSON document attached to the update.</param>
    public virtual void UpdateDevice(string topicKind, JsonDocument jsonDocument) {
        HadStateUpdate = true;
        var newLoraSignalStrength = JsonHelpers.GetInt32(jsonDocument, "data", "loraInfo", "signal");
        if (LoraSignalStrength != newLoraSignalStrength) {
            LoraSignalStrength = newLoraSignalStrength;
            Log.Debug($"Device {Information.DeviceId} signal strength is {newLoraSignalStrength}");
        }
    }

    /// <summary>
    /// Creates a device class.
    /// </summary>
    /// <param name="netId">Network ID.</param>
    /// <param name="information">Device information.</param>
    /// <returns></returns>
    public static YoLinkDevice Create(string netId, YoLinkDeviceInformation information) {
        return information.Type switch {
            "DoorSensor" => new YoLinkDoorSensorDevice(netId, information),
            "Switch" => new YoLinkSwitchDevice(netId, information),
            "THSensor" => new YoLinkTHSensorDevice(netId, information),
            _ => new YoLinkUnknownDevice(netId, information),
        };
    }

    /// <summary>
    /// Request state update from device.
    /// </summary>
    /// <param name="mqttClient">MQTT client.</param>
    public abstract void RequestStateUpdate(IMqttClient? mqttClient);

    /// <summary>
    /// Returns string representation.
    /// </summary>
    public override string ToString() {
        return Information.DeviceId + " " + Information.Name + " (" + Information.Type + ")";
    }

}
