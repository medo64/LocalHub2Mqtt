namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;
using MQTTnet;
using Serilog;

[DebuggerDisplay("{Information.Type}")]
internal sealed class YoLinkSwitchDevice : YoLinkDevice {

    internal YoLinkSwitchDevice(string netId, YoLinkDeviceInformation information)
        : base(netId, information) {
    }


    /// <summary>
    /// Gets switch state.
    /// </summary>
    public YoLinkSwitchState SwitchState { get; private set; } = YoLinkSwitchState.Unknown;


    /// <summary>
    /// Updates device infomation.
    /// </summary>
    /// <param name="topicKind">Update kind.</param>
    /// <param name="jsonDocument">JSON document attached to the update.</param>
    public override void UpdateDevice(string topicKind, JsonDocument jsonDocument) {
        base.UpdateDevice(topicKind, jsonDocument);

        var jsonEvent = JsonHelpers.GetString(jsonDocument, "event");  // report
        var jsonMethod = JsonHelpers.GetString(jsonDocument, "method");  // response

        if ("Switch.setState".Equals(jsonEvent) || "Switch.getState".Equals(jsonMethod)) {
            var jsonState = JsonHelpers.GetString(jsonDocument, "data", "state");
            var newSwitchState = jsonState switch {
                "open" => YoLinkSwitchState.On,
                "closed" => YoLinkSwitchState.Off,
                _ => YoLinkSwitchState.Unknown,
            };
            if (SwitchState != newSwitchState) {
                SwitchState = newSwitchState;
                Log.Information($"Switch device {Information.DeviceId} state is {newSwitchState}");
            }
        }
    }

    public override void RequestStateUpdate(IMqttClient? mqttClient) {
        if (mqttClient == null) { return; }

        var payload = JsonSerializer.Serialize(new {
            method = "Switch.getState",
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
