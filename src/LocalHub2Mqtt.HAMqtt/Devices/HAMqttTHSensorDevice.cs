// namespace LocalHub2Mqtt;

// using System;
// using System.Text.Json;
// using Microsoft.VisualBasic;

// /// <summary>
// /// Temperature and Humidity sensor.
// /// </summary>
// public sealed class HAMqttTHSensorDevice : HAMqttDevice {

//     public HAMqttTHSensorDevice(HAMqttDeviceInformation information)
//         : base(information) {
//     }

//     #region ITemperature/IHumidity

//     /// <summary>
//     /// Raised when value updates.
//     /// </summary>
//     public event Action<EventArgs>? MeasurementUpdated;

//     /// <summary>
//     /// Gets temperature.
//     /// </summary>
//     public double? Temperature {
//         get;
//         set {
//             field = value;
//             TemperatureUpdated?.Invoke(EventArgs.Empty);
//             MeasurementUpdated?.Invoke(EventArgs.Empty);
//         }
//     }

//     /// <summary>
//     /// Raised when value updates.
//     /// </summary>
//     public event Action<EventArgs>? TemperatureUpdated;

//     /// <summary>
//     /// Gets humidity.
//     /// </summary>
//     public double? Humidity {
//         get;
//         set {
//             field = value;
//             HumidityUpdated?.Invoke(EventArgs.Empty);
//             MeasurementUpdated?.Invoke(EventArgs.Empty);
//         }
//     }

//     #endregion ITemperature/IHumidity


//     /// <summary>
//     /// Returns JSON information for each sensor.
//     /// </summary>
//     internal override MqttMessage[] GetSensorSetupMqttMessage() {
//         return [
//             new MqttMessage($"homeassistant/sensor/{Information.UniqueIdentifierBase}/temperature/config",
//                 JsonSerializer.Serialize(new {
//                     name = "Temperature",
//                     unique_id = $"{Information.UniqueIdentifierBase}_temperature",
//                     state_topic = $"homeassistant/sensor/{Information.UniqueIdentifierBase}/temperature/state",
//                     device_class = "temperature",
//                     state_class = "measurement",
//                     unit_of_measurement = "°C",
//                     device = new {
//                         identifiers = new string[]{ $"{Information.UniqueIdentifierBase}_device" },
//                         name = Information.Name,
//                         manufacturer=Information.Manufacturer,
//                         model = Information.Model,
//                     }
//                 })),
//             new MqttMessage($"homeassistant/sensor/{Information.UniqueIdentifierBase}/humidity/config",
//                 JsonSerializer.Serialize(new {
//                     name = "Humidity",
//                     unique_id = $"{Information.UniqueIdentifierBase}_humidity",
//                     state_topic = $"homeassistant/sensor/{Information.UniqueIdentifierBase}/humidity/state",
//                     device_class = "humidity",
//                     state_class = "measurement",
//                     unit_of_measurement = "%",
//                     device = new {
//                         identifiers = new string[]{ $"{Information.UniqueIdentifierBase}_device" },
//                         name = Information.Name,
//                         manufacturer=Information.Manufacturer,
//                         model = Information.Model,
//                     }
//                 })),
//         ];
//     }

//     /// <summary>
//     /// Returns JSON information for each measurement.
//     /// </summary>
//     internal override MqttMessage[] GetMeasurementMqttMessage() {
//         return [];
//     }

// }
