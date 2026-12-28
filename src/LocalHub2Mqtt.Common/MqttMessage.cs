namespace LocalHub2Mqtt;

using System;
using System.Buffers;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

/// <summary>
/// MQTT message.
/// </summary>
[DebuggerDisplay("{Topic} {Payload}")]
public abstract record MqttMessage {

    /// <summary>
    /// Creates a new MQTT message.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="payload">Payload.</param>
    protected MqttMessage(string topic, string payload) {
        Topic = topic;
        Payload = payload;
    }

    /// <summary>
    /// Creates a new MQTT message.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="payload">Payload.</param>
    protected MqttMessage(string topic, ReadOnlySequence<byte> payload) {
        Topic = topic;
        Payload = Encoding.UTF8.GetString(payload);
    }

    /// <summary>
    /// Creates a new MQTT message.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="payload">Payload.</param>
    protected MqttMessage(string topic, object payload) {
        Topic = topic;
        Payload = JsonSerializer.Serialize(payload);
    }

    /// <summary>
    /// Gets topic.
    /// </summary>
    public string Topic { get; }

    /// <summary>
    /// Gets kind from topic (the last portion).
    /// </summary>
    public string? TopicKind {
        get {
            var topicParts = Topic.Split('/', StringSplitOptions.TrimEntries);
            return (topicParts.Length > 0) ? topicParts[^1] : null;
        }
    }

    /// <summary>
    /// Returns a part of topic.
    /// </summary>
    /// <param name="index">Part index.</param>
    public string? GetTopicPart(int index) {
        var topicParts = Topic.Split('/', StringSplitOptions.TrimEntries);
        return (topicParts.Length > index) ? topicParts[index] : null;
    }

    /// <summary>
    /// Gets payload.
    /// </summary>
    public string Payload { get; }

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

}
