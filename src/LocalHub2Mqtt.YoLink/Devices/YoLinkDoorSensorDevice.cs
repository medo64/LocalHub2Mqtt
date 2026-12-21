namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;

/// <summary>
/// Door sensor.
/// </summary>
public sealed class YoLinkDoorSensorDevice : YoLinkDevice {

    internal YoLinkDoorSensorDevice(YoLinkDeviceInformation information)
        : base(information) {
    }


    /// <summary>
    /// Gets state of door.
    /// </summary>
    public YoLinkDoorState DoorState { get; private set; } = YoLinkDoorState.Unknown;


    /// <summary>
    /// Updates device infomation.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    internal override bool UpdateState(YoLinkMqttMessageEventArgs message) {
        var jsonDocument = message.PayloadAsJsonDocument;
        if (jsonDocument is null) { return false; }

        if ("report".Equals(message.Kind, StringComparison.Ordinal)) {
            var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");
            if (!"DoorSensor.setState".Equals(jsonEvent)) { return false; }
        } else if ("response".Equals(message.Kind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if (!"DoorSensor.getState".Equals(jsonMethod)) { return false; }
        }

        var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state", "state");
        var newDoorState = jsonState switch {
            "open" => YoLinkDoorState.Open,
            "closed" => YoLinkDoorState.Closed,
            _ => YoLinkDoorState.Unknown,
        };

        if ((newDoorState != YoLinkDoorState.Unknown) && (DoorState != newDoorState)) {
            DoorState = newDoorState;
            Log.Information($"DoorSensor device {Information.DeviceId} state is {DoorState}");
        }

        return base.UpdateState(message);
    }

    /// <summary>
    /// Returns JSON payload for state update.
    /// </summary>
    internal override string? GetStateUpdatePayload() {
        return JsonSerializer.Serialize(new {
            method = "DoorSensor.getState",
            targetDevice = DeviceId,
            token = Information.Token,
            msgid = Guid.CreateVersion7().ToString(),
            time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            @params = new { }
        });
        // var message = new MqttApplicationMessageBuilder()
        //         .WithTopic($"ylsubnet/{netId}/{DeviceId}/request")
        //         .WithPayload(payload)
        //         .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce)
        //         .Build();
        // mqttClient.PublishAsync(message).ConfigureAwait(false).GetAwaiter().GetResult();
    }

}
