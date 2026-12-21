namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;

/// <summary>
/// Switch device.
/// </summary>
public sealed class YoLinkSwitchDevice : YoLinkDevice {

    internal YoLinkSwitchDevice(YoLinkDeviceInformation information)
        : base(information) {
    }


    /// <summary>
    /// Gets switch state.
    /// </summary>
    public YoLinkSwitchState SwitchState { get; private set; } = YoLinkSwitchState.Unknown;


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
        var newSwitchState = jsonState switch {
            "open" => YoLinkSwitchState.On,
            "closed" => YoLinkSwitchState.Off,
            _ => YoLinkSwitchState.Unknown,
        };

        if ((newSwitchState != YoLinkSwitchState.Unknown) && (SwitchState != newSwitchState)) {
            SwitchState = newSwitchState;
            Log.Information($"Switch device {Information.DeviceId} state is {SwitchState}");
        }

        return base.UpdateState(message);
    }

    /// <summary>
    /// Returns JSON payload for state update.
    /// </summary>
    internal override string? GetStateUpdatePayload() {
        return JsonSerializer.Serialize(new {
            method = "Switch.getState",
            targetDevice = DeviceId,
            token = Information.Token,
            msgid = Guid.CreateVersion7().ToString(),
            time = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            @params = new { }
        });
    }

}
