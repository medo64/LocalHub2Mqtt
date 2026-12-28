namespace LocalHub2Mqtt;

using System;
using System.Buffers;

/// <summary>
/// Home Assistant MQTT message.
/// </summary>
public sealed record HAMqttMessage : MqttMessage {

    /// <summary>
    /// Creates a new MQTT message.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="payload">Payload.</param>
    public HAMqttMessage(string topic, string payload)
        : base(topic, payload) {
    }

    /// <summary>
    /// Creates a new MQTT message.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="payload">Payload.</param>
    public HAMqttMessage(string topic, ReadOnlySequence<byte> payload)
        : base(topic, payload) {
    }

    /// <summary>
    /// Creates a new MQTT message.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="payload">Payload.</param>
    public HAMqttMessage(string topic, object payload)
        : base(topic, payload) {
    }

}
