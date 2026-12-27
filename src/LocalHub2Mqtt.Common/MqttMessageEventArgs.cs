namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;

[DebuggerDisplay("{DeviceID}")]
public abstract class MqttMessageEventArgs : EventArgs {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="deviceID">Device ID.</param>
    /// <param name="innerMessage">MQTT message.</param>
    protected MqttMessageEventArgs(string deviceID, MqttMessage innerMessage) {
        DeviceID = deviceID;
        InnerMessage = innerMessage;
    }


    /// <summary>
    /// Gets device ID.
    /// </summary>
    public string DeviceID { get; }


    /// <summary>
    /// Gets message.
    /// </summary>
    private MqttMessage InnerMessage { get; }


    /// <summary>
    /// Gets topic.
    /// </summary>
    public string Topic { get { return InnerMessage.Topic; } }

    /// <summary>
    /// Gets kind from topic (the last portion).
    /// </summary>
    public string? TopicSuffix { get { return InnerMessage.TopicKind; } }

    /// <summary>
    /// Returns a part of topic.
    /// </summary>
    /// <param name="index">Part index.</param>
    public string? GetTopicPart(int index) {
        return InnerMessage.GetTopicPart(index);
    }


    /// <summary>
    /// Gets payload.
    /// </summary>
    public string Payload { get { return InnerMessage.Payload; } }

    /// <summary>
    /// Gets JSON document generated from payload.
    /// </summary>
    public JsonDocument? PayloadAsJsonDocument { get { return InnerMessage.PayloadAsJsonDocument; } }

}
