namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;
using System.Text.Json;

public sealed class YLMqttMessageEventArgs : MqttMessageEventArgs {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="deviceID">Device ID.</param>
    /// <param name="message">MQTT message.</param>
    public YLMqttMessageEventArgs(string deviceID, YLMqttMessage message)
        : base(deviceID, message) {
        Message = message;
    }

    /// <summary>
    /// Gets message.
    /// </summary>
    public YLMqttMessage Message { get; }

}
