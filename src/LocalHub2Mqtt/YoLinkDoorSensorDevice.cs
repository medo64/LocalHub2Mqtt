namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;

[DebuggerDisplay("{Information.Type}")]
internal sealed class YoLinkDoorSensorDevice : YoLinkDevice {

    public YoLinkDoorSensorDevice(string netId, YoLinkDeviceInformation information)
        : base(netId, information) {
    }


    public YoLinkDoorState DoorState { get; private set; } = YoLinkDoorState.Unknown;


    public override void UpdateState(JsonDocument jsonDocument) {
        base.UpdateState(jsonDocument);

        var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");  // report
        var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");  // response

        if ("DoorSensor.setState".Equals(jsonEvent) || "DoorSensor.getState".Equals(jsonMethod)) {
            var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state", "state");
            var newDoorState = jsonState switch {
                "open" => YoLinkDoorState.Open,
                "closed" => YoLinkDoorState.Closed,
                _ => YoLinkDoorState.Unknown,
            };
            if (DoorState != newDoorState) {
                DoorState = newDoorState;
                Log.Information($"DoorSensor device {Information.DeviceId} state is {newDoorState}");
            }
        }
    }

    public override void RequestStateUpdate(IMqttClient? mqttClient) {
        if (mqttClient == null) { return; }

        var payload = JsonSerializer.Serialize(new {
            method = "DoorSensor.getState",
            targetDevice = DeviceId,
            token = Information.Token,
            msgid = Guid.CreateVersion7().ToString(),
            time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            @params = new { }
        });
        var message = new MqttApplicationMessageBuilder()
                .WithTopic($"ylsubnet/{NetId}/{DeviceId}/request")
                .WithPayload(payload)
                .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce)
                .Build();
        mqttClient.PublishAsync(message).ConfigureAwait(false).GetAwaiter().GetResult();
    }

}
