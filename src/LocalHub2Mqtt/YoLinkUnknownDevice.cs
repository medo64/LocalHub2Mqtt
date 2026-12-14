namespace LocalHub2Mqtt;

using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;

[DebuggerDisplay("{Information.Type}")]
internal sealed class YoLinkUnknownDevice : YoLinkDevice {

    public YoLinkUnknownDevice(string netId, YoLinkDeviceInformation information)
        : base(netId, information) {
        Log.Debug($"Unknown device {information.DeviceId} of type {information.Type}");
    }


    public override void UpdateState(JsonDocument jsonDocument) { }

    public override void RequestStateUpdate(IMqttClient? mqttClient) { }

}
