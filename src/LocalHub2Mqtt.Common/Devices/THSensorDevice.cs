namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;
using Serilog;

/// <summary>
/// Temperature and humidity sensor.
/// https://doc.yosmart.com/docs/yolinkapi/THSensor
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
        var anyUpdate = false;
        ProcessYLStateUpdate(message, ref anyUpdate);
        return anyUpdate;
    }

    /// <summary>
    /// Updates device from YoLink message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    /// <param name="anyUpdate">If true, an update has been made</param>
    protected override void ProcessYLStateUpdate(MqttMessage message, ref bool anyUpdate) {
        var jsonDocument = message.PayloadAsJsonDocument;
        if (jsonDocument is null) { return; }

        if ("report".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");
            if ("THSensor.setState".Equals(jsonEvent)) {
                var newTemperature = JsonHelpers.GetDouble(jsonDocument, "data", "state", "temperature");
                if ((newTemperature is not null) && (Temperature != newTemperature)) {
                    Temperature = newTemperature;
                    anyUpdate = true;
                    Log.Information($"{nameof(SwitchDevice)} {this}: YL report updated temperature to {Temperature:0.0}°C");
                }
                var newHumidity = JsonHelpers.GetDouble(jsonDocument, "data", "state", "humidity");
                if ((newHumidity is not null) && (Humidity != newHumidity)) {
                    Humidity = newHumidity;
                    anyUpdate = true;
                    Log.Information($"{nameof(SwitchDevice)} {this}: YL report updated humidity to {Humidity:0.0}%");
                }
            }
        } else if ("response".Equals(message.TopicKind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if ("THSensor.getState".Equals(jsonMethod)) {
                var newTemperature = JsonHelpers.GetDouble(jsonDocument, "data", "state", "temperature");
                if ((newTemperature is not null) && (Temperature != newTemperature)) {
                    Temperature = newTemperature;
                    anyUpdate = true;
                    Log.Information($"{nameof(SwitchDevice)} {this}: YL response updated temperature to {Temperature:0.0}°C");
                }
                var newHumidity = JsonHelpers.GetDouble(jsonDocument, "data", "state", "humidity");
                if ((newHumidity is not null) && (Humidity != newHumidity)) {
                    Humidity = newHumidity;
                    anyUpdate = true;
                    Log.Information($"{nameof(SwitchDevice)} {this}: YL response updated humidity to {Humidity:0.0}%");
                }
            }
        }

        base.ProcessYLStateUpdate(message, ref anyUpdate);
    }

    /// <summary>
    /// Updates device from HA message.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public override bool ProcessHAStateUpdate(MqttMessage message) {
        return false;
    }

    /// <summary>
    /// Returns MQTT message for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<MqttMessage> ComposeYLStateGetMqttMessage(string netId) {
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
    /// Returns MQTT message for state set.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    public override IEnumerable<MqttMessage> ComposeYLStateSetMqttMessage(string netId) {
        return [];
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant device setup.
    /// </summary>
    public override IEnumerable<MqttMessage> ComposeHADeviceSetupMqttMessage() {
        yield return new MqttMessage(
            $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/temperature/config",
            JsonSerializer.Serialize(new {
                name = "Temperature",
                unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_temperature",
                state_topic = $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/temperature",
                device_class = "temperature",
                state_class = "measurement",
                unit_of_measurement = "°C",
                device = new {
                    identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                    name = HADeviceInformation.Name,
                    manufacturer = HADeviceInformation.Manufacturer,
                    model = HADeviceInformation.Model,
                }
            })
        );

        yield return new MqttMessage(
            $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/humidity/config",
            JsonSerializer.Serialize(new {
                name = "Humidity",
                unique_id = $"{HADeviceInformation.UniqueIdentifierBase}_humidity",
                state_topic = $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/humidity",
                device_class = "humidity",
                state_class = "measurement",
                unit_of_measurement = "%",
                device = new {
                    identifiers = new string[] { $"{HADeviceInformation.UniqueIdentifierBase}_device" },
                    name = HADeviceInformation.Name,
                    manufacturer = HADeviceInformation.Manufacturer,
                    model = HADeviceInformation.Model,
                }
            })
        );

        foreach (var message in base.ComposeHADeviceSetupMqttMessage()) { yield return message; }
    }

    /// <summary>
    /// Returns MQTT message for Home Assistant state update.
    /// </summary>
    public override IEnumerable<MqttMessage> ComposeHAStateSetMqttMessage() {
        if (Temperature != null) {
            yield return new MqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/temperature",
                Temperature.Value.ToString("0.0", CultureInfo.InvariantCulture)
            );
        }

        if (Humidity != null) {
            yield return new MqttMessage(
                $"homeassistant/sensor/{HADeviceInformation.UniqueIdentifierBase}/humidity",
                Humidity.Value.ToString("0.0", CultureInfo.InvariantCulture)
            );
        }

        foreach (var message in base.ComposeHAStateSetMqttMessage()) { yield return message; }
    }

    #endregion Updates

}