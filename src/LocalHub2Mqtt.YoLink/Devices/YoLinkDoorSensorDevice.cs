namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;
using LocalHub2Mqtt;

/// <summary>
/// Door sensor.
/// </summary>
public sealed class YoLinkDoorSensorDevice : YoLinkDevice, IDoorState {

    internal YoLinkDoorSensorDevice(YoLinkDeviceInformation information)
        : base(information) {
    }


    #region IDoorState

    /// <summary>
    /// Gets state of door.
    /// </summary>
    public DoorState? DoorState {
        get;
        set {
            field = value;
            DoorStateUpdated?.Invoke(EventArgs.Empty);
        }
    }

    /// <summary>
    /// Raised when value updates.
    /// </summary>
    public event Action<EventArgs>? DoorStateUpdated;

    #endregion IDoorState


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
        var newState = jsonState switch {
            "open" => LocalHub2Mqtt.DoorState.Open,
            "closed" => LocalHub2Mqtt.DoorState.Closed,
            _ => default(DoorState?),
        };

        if ((newState != null) && (DoorState != newState)) {
            DoorState = newState;
            Log.Information($"DoorSensor device {Information.DeviceId} state is {DoorState}");
        }

        return base.UpdateState(message);
    }

    /// <summary>
    /// Returns JSON payload for state update.
    /// </summary>
    /// <param name="netId">YoLink Net ID.</param>
    internal override MqttMessage? GetStateUpdateMqttMessage(string netId) {
        return new MqttMessage($"ylsubnet/{netId}/{DeviceId}/request",
            JsonSerializer.Serialize(new {
                method = "DoorSensor.getState",
                targetDevice = DeviceId,
                token = Information.Token,
                msgid = Guid.CreateVersion7().ToString(),
                time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                @params = new { }
            }));
    }

}
