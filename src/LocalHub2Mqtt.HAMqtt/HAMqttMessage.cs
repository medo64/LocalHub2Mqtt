namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;

/// <summary>
/// MQTT message.
/// </summary>
[DebuggerDisplay("{Topic} {Payload}")]
public sealed record HAMqttMessage {

    /// <summary>
    /// Creates a new MQTT message.
    /// </summary>
    /// <param name="topic">Topic.</param>
    /// <param name="jsonPayload">Payload.</param>
    public HAMqttMessage(string topic, string jsonPayload) {
        Topic = topic;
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

}
