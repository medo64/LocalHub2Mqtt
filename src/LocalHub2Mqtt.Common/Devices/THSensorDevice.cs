namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Serilog;

/// <summary>
/// Temperature and humidity sensor.
/// </summary>
public sealed class YoLinkTHSensorDevice : Device {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="information"></param>
    internal YoLinkTHSensorDevice(YLDeviceInformation information)
        : base(information) {
    }


    /// <summary>
    /// Gets temperature.
    /// </summary>
    public double? Temperature { get; private set; }

    /// <summary>
    /// Gets humidity.
    /// </summary>
    public double? Humidity { get; private set; }


    #region Updates

    /// <summary>
    /// Updates device from YoLink message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public override bool ProcessYLStateUpdate(MqttMessage message) {
        var jsonDocument = message.PayloadAsJsonDocument;
        if (jsonDocument is null) { return false; }

        if ("report".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");
            if (!"THSensor.setState".Equals(jsonEvent)) { return false; }
        } else if ("response".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if (!"THSensor.getState".Equals(jsonMethod)) { return false; }
        }

        var newTemperature = JsonHelpers.GetDouble(jsonDocument, "data", "state", "temperature");
        if (newTemperature is not null) {
            Temperature = newTemperature;
            Log.Information($"{nameof(SwitchDevice)} updated temperature is {Temperature:0.0}°C");
        }

        var newHumidity = JsonHelpers.GetDouble(jsonDocument, "data", "state", "humidity");
        if (newHumidity is not null) {
            Humidity = newHumidity;
            Log.Information($"{nameof(SwitchDevice)} updated humidity is {Humidity:0.0}%");
        }

        return base.ProcessYLStateUpdate(message);
    }

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override MqttMessage[] ComposeYLStateUpdateMqttMessage(string netId) {
        return [
            new MqttMessage($"ylsubnet/{netId}/{YLDeviceInformation.ID}/request",
                JsonSerializer.Serialize(new {
                    method = "THSensor.getState",
                    targetDevice = YLDeviceInformation.ID,
                    token = YLDeviceInformation.Token,
                    msgid = Guid.CreateVersion7().ToString(),
                    time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                    @params = new { }
                })
            )
        ];
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant device setup.
    /// </summary>
    public override MqttMessage[] ComposeHADeviceSetupMqttMessage() {
        return [
            new MqttMessage($"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/temperature/config",
                JsonSerializer.Serialize(new {
                    name = "Temperature",
                    unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_temperature",
                    state_topic = $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/temperature/state",
                    device_class = "temperature",
                    state_class = "measurement",
                    unit_of_measurement = "°C",
                    device = new {
                        identifiers = new string[]{ $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                        name = HADeviceInformation.Name,
                        manufacturer=HADeviceInformation.Manufacturer,
                        model = HADeviceInformation.Model,
                    }
                })),
            new MqttMessage($"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/humidity/config",
                JsonSerializer.Serialize(new {
                    name = "Humidity",
                    unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_humidity",
                    state_topic = $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/humidity/state",
                    device_class = "humidity",
                    state_class = "measurement",
                    unit_of_measurement = "%",
                    device = new {
                        identifiers = new string[]{ $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                        name = HADeviceInformation.Name,
                        manufacturer=HADeviceInformation.Manufacturer,
                        model = HADeviceInformation.Model,
                    }
                })),
        ];
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant state update.
    /// </summary>
    public override MqttMessage[] ComposeHAStateUpdateMqttMessage() {
        var messages = new List<MqttMessage>();
        if (Temperature != null) {
            messages.Add(new MqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/temperature/state",
                Temperature.Value.ToString("0.0", CultureInfo.InvariantCulture)
            ));
        }
        if (Humidity != null) {
            messages.Add(new MqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/humidity/state",
                Humidity.Value.ToString("0.0", CultureInfo.InvariantCulture)
            ));
        }
        return messages.ToArray();
    }

    #endregion Updates

}