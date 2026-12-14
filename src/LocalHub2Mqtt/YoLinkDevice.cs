namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;

[DebuggerDisplay("{Information.Type}")]
internal abstract class YoLinkDevice {

    public YoLinkDevice(string netId, YoLinkDeviceInformation information) {
        NetId = netId;
        Information = information;
    }

    public string NetId { get; private set; }
    public string DeviceId { get { return Information.DeviceId; } }
    public YoLinkDeviceInformation Information { get; private set; }

    public int? LoraSignalStrength { get; private set; }
    public bool HadStateUpdate { get; private set; }


    public void UpdateInformation(YoLinkDeviceInformation information) {
        Information = information;
    }

    public virtual void UpdateState(JsonDocument jsonDocument) {
        HadStateUpdate = true;
        var newLoraSignalStrength = JsonHelpers.GetInt32(jsonDocument, "data", "loraInfo", "signal");
        if (LoraSignalStrength != newLoraSignalStrength) {
            LoraSignalStrength = newLoraSignalStrength;
            Log.Debug($"Device {Information.DeviceId} signal strength is {newLoraSignalStrength}");
        }
    }


    public static YoLinkDevice Create(string netId, YoLinkDeviceInformation information) {
        return information.Type switch {
            "DoorSensor" => new YoLinkDoorSensorDevice(netId, information),
            "Switch" => new YoLinkSwitchDevice(netId, information),
            "THSensor" => new YoLinkTHSensorDevice(netId, information),
            _ => new YoLinkUnknownDevice(netId, information),
        };
    }

    public abstract void RequestStateUpdate(IMqttClient? mqttClient);

}
