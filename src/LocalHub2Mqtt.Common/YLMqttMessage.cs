namespace LocalHub2Mqtt;

using System;
using System.Buffers;

/// <summary>
/// YoLink MQTT message.
/// </summary>
public sealed record YLMqttMessage : MqttMessage {

    /// <summary>
    /// Creates a new MQTT message.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="payload">Payload.</param>
    public YLMqttMessage(string topic, string payload)
        : base(topic, payload) {
    }

    /// <summary>
    /// Creates a new MQTT message.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="payload">Payload.</param>
    public YLMqttMessage(string topic, ReadOnlySequence<byte> payload)
        : base(topic, payload) {
    }

    /// <summary>
    /// Creates a new MQTT message.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="payload">Payload.</param>
    public YLMqttMessage(string topic, object payload)
        : base(topic, payload) {
    }

}
