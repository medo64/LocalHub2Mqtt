namespace LocalHub2Mqtt;

using System;
using System.Buffers;
using System.Text;
using System.Text.Json;
using MQTTnet;

internal sealed class YoLinkMqttMessageEventArgs : EventArgs {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="payload">Payload.</param>
    public YoLinkMqttMessageEventArgs(MqttApplicationMessage message) {
        Topic = message.Topic;
        Payload = Encoding.UTF8.GetString(message.Payload);

        var topicParts = message.Topic.Split('/', StringSplitOptions.TrimEntries);
        if ((topicParts.Length == 4) && (topicParts[0].Equals("ylsubnet", StringComparison.Ordinal))) {
            NetId = topicParts[1];
            DeviceId = topicParts[2];
            Kind = topicParts[3];
        }
    }

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="netId">YoLink Net Id.</param>
    /// <param name="deviceId">YoLink device ID.</param>
    /// <param name="kind">YoLink message kind.</param>
    /// <param name="payload">Payload.</param>
    private YoLinkMqttMessageEventArgs(string netId, string deviceId, string kind, string jsonPayload) {
        NetId = netId;
        DeviceId = deviceId;
        Kind = kind;

        Topic = "ylsubnet/" + netId + "/" + deviceId + "/" + kind;
        Payload = jsonPayload;
    }


    /// <summary>
    /// Gets topic.
    /// </summary>
    public string Topic { get; }

    /// <summary>
    /// Gets payload.
    /// </summary>
    public string Payload { get; }


    /// <summary>
    /// Gets Net ID from topic.
    /// </summary>
    public string? NetId { get; }

    /// <summary>
    /// Gets device ID from topic.
    /// </summary>
    public string? DeviceId { get; }

    /// <summary>
    /// Gets kind from topic.
    /// </summary>
    public string? Kind { get; }

    private JsonDocument? _payloadAsJsonDocument;
    /// <summary>
    /// Gets JSON document generated from payload.
    /// </summary>
    public JsonDocument? PayloadAsJsonDocument {
        get {
            if (_payloadAsJsonDocument is null) {
                try {
                    _payloadAsJsonDocument = JsonDocument.Parse(Payload);
                } catch (JsonException) { }  // ignore that it will try parsing again on next access if error happens
            }
            return _payloadAsJsonDocument;
        }
    }

    /// <summary>
    /// Returns a new request.
    /// </summary>
    /// <param name="netId">YoLink Net Id.</param>
    /// <param name="deviceId">YoLink device ID.</param>
   /// <param name="jsonPayload">JSON payload.</param>
    public static YoLinkMqttMessageEventArgs CreateRequest(string netId, string deviceId, string jsonPayload) {
        return new YoLinkMqttMessageEventArgs(netId, deviceId, "request", jsonPayload);
    }

}
