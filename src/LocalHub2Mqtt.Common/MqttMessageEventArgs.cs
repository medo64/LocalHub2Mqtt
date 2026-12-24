namespace LocalHub2Mqtt;

using System;
using System.Text.Json;

public sealed class MqttMessageEventArgs : EventArgs {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="message">MQTT message.</param>
    public MqttMessageEventArgs(MqttMessage message) {
        Message = message;
    }


    /// <summary>
    /// Gets message.
    /// </summary>
    public MqttMessage Message { get; }


    /// <summary>
    /// Gets topic.
    /// </summary>
    public string Topic { get { return Message.Topic; } }

    /// <summary>
    /// Gets kind from topic (the last portion).
    /// </summary>
    public string? TopicKind { get { return Message.TopicKind; } }

    /// <summary>
    /// Returns a part of topic.
    /// </summary>
    /// <param name="index">Part index.</param>
    public string? GetTopicPart(int index) {
        return Message.GetTopicPart(index);
    }


    /// <summary>
    /// Gets payload.
    /// </summary>
    public string Payload { get { return Message.Payload; } }

    /// <summary>
    /// Gets JSON document generated from payload.
    /// </summary>
    public JsonDocument? PayloadAsJsonDocument { get { return Message.PayloadAsJsonDocument; } }

}
