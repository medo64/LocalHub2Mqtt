namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;

[DebuggerDisplay("{Information.Type}")]
internal sealed class YoLinkTHSensorDevice : YoLinkDevice {

    public YoLinkTHSensorDevice(string netId, YoLinkDeviceInformation information)
        : base(netId, information) {
    }


    /// <summary>
    /// Gets temperature.
    /// </summary>
    public double? Temperature { get; private set; } = null;

    /// <summary>
    /// Gets humidity.
    /// </summary>
    public double? Humidity { get; private set; } = null;


    /// <summary>
    /// Updates device infomation.
    /// </summary>
    /// <param name="topicKind">Update kind.</param>
    /// <param name="jsonDocument">JSON document attached to the update.</param>
    public override void UpdateDevice(string topicKind, JsonDocument jsonDocument) {
        base.UpdateDevice(topicKind, jsonDocument);

        var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");  // report
        var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");  // response

        if ("THSensor.setState".Equals(jsonEvent) || "THSensor.getState".Equals(jsonMethod)) {
            var newTemperature = JsonHelpers.GetDouble(jsonDocument, "data", "state", "temperature");
            if (Temperature != newTemperature) {
                Temperature = newTemperature;
                Log.Information($"THSensor device {Information.DeviceId} temperature is {newTemperature:0.0}");
            }

            var newHumidity = JsonHelpers.GetDouble(jsonDocument, "data", "state", "humidity");
            if (Humidity != newHumidity) {
                Humidity = newHumidity;
                Log.Information($"THSensor device {Information.DeviceId} humidity is {newHumidity:0.0}");
            }
        }
    }

    public override void RequestStateUpdate(IMqttClient? mqttClient) {
        if (mqttClient == null) { return; }

        var payload = JsonSerializer.Serialize(new {
            method = "THSensor.getState",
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

        mqttClient?.PublishAsync(message).ConfigureAwait(false).GetAwaiter().GetResult();
    }

}
