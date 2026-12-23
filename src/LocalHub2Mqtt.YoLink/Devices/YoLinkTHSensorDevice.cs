namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;

/// <summary>
/// Temperature and humidity sensor.
/// </summary>
public sealed class YoLinkTHSensorDevice : YoLinkDevice, ITemperature, IHumidity {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="information"></param>
    internal YoLinkTHSensorDevice(YoLinkDeviceInformation information)
        : base(information) {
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
    /// <param name="message">MQTT message.</param>
    internal override bool UpdateState(YoLinkMqttMessageEventArgs message) {
        var jsonDocument = message.PayloadAsJsonDocument;
        if (jsonDocument is null) { return false; }

        if ("report".Equals(message.Kind, StringComparison.Ordinal)) {
            var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");
            if (!"THSensor.setState".Equals(jsonEvent)) { return false; }
        } else if ("response".Equals(message.Kind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if (!"THSensor.getState".Equals(jsonMethod)) { return false; }
        }

        var newTemperature = JsonHelpers.GetDouble(jsonDocument, "data", "state", "temperature");
        if ((newTemperature is not null) && (Temperature != newTemperature)) {
            Temperature = newTemperature;
            Log.Information($"THSensor device {Information.DeviceId} temperature is {Temperature:0.0}°C");
        }

        var newHumidity = JsonHelpers.GetDouble(jsonDocument, "data", "state", "humidity");
        if ((newHumidity is not null) && (Humidity != newHumidity)) {
            Humidity = newHumidity;
            Log.Information($"THSensor device {Information.DeviceId} humidity is {Humidity:0.0}%");
        }

        return base.UpdateState(message);
    }

    /// <summary>
    /// Returns JSON payload for state update.
    /// </summary>
    internal override string? GetStateUpdatePayload() {
        return JsonSerializer.Serialize(new {
            method = "THSensor.getState",
            targetDevice = DeviceId,
            token = Information.Token,
            msgid = Guid.CreateVersion7().ToString(),
            time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            @params = new { }
        });
    }

}
