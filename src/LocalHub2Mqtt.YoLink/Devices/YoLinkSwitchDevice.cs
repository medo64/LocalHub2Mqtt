namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;
using LocalHub2Mqtt;

/// <summary>
/// Switch device.
/// </summary>
public sealed class YoLinkSwitchDevice : YoLinkDevice, ISwitchState {

    internal YoLinkSwitchDevice(YoLinkDeviceInformation information)
        : base(information) {
    }


    #region ISwitchState

    /// <summary>
    /// Gets switch state.
    /// </summary>
    public SwitchState? SwitchState {
        get;
        set {
            field = value;
            SwitchStateUpdated?.Invoke(EventArgs.Empty);

        }
    }

    /// <summary>
    /// Raised when value updates.
    /// </summary>
    public event Action<EventArgs>? SwitchStateUpdated;

    #endregion ISwitchState


    /// <summary>
    /// Updates device infomation.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    internal override bool UpdateState(YoLinkMqttMessageEventArgs message) {
        var jsonDocument = message.PayloadAsJsonDocument;
        if (jsonDocument is null) { return false; }

        if ("report".Equals(message.Kind, StringComparison.Ordinal)) {
            var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");
            if (!"Switch.setState".Equals(jsonEvent)) { return false; }
        } else if ("response".Equals(message.Kind, StringComparison.Ordinal)) {
            var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");
            if (!"Switch.getState".Equals(jsonMethod)) { return false; }
        }

        var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state");
        var newState = jsonState switch {
            "open" => LocalHub2Mqtt.SwitchState.On,
            "closed" => LocalHub2Mqtt.SwitchState.Off,
            _ => default(SwitchState?),
        };

        if ((newState != null) && (SwitchState != newState)) {
            SwitchState = newState;
            Log.Information($"Switch device {Information.DeviceId} state is {SwitchState}");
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
                method = "Switch.getState",
                targetDevice = DeviceId,
                token = Information.Token,
                msgid = Guid.CreateVersion7().ToString(),
                time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                @params = new { }
            }));
    }

}
