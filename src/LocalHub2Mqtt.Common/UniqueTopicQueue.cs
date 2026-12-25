namespace LocalHub2Mqtt;

using System;
using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using Serilog;

/// <summary>
/// Message queue without duplicates
/// </summary>
public sealed class UniqueTopicQueue {

    public UniqueTopicQueue(string name) {
        Name = name;
    }

    private readonly string Name;
    private readonly ConcurrentDictionary<string, MqttMessage> MessageByTopic = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<MqttMessage> Messages = new();


    /// <summary>
    /// Try enqueuing the new message.
    /// </summary>
    /// <param name="message">Message.</param>
    public bool TryEnqueue(MqttMessage message) {
        if (MessageByTopic.TryAdd(message.Topic, message)) {
            Log.Verbose($"{nameof(UniqueTopicQueue)}/{Name}: Enqueuing topic {message.Topic} ({Messages.Count} already pending)");
            Messages.Enqueue(message);
            return true;
        } else {
            Log.Verbose($"{nameof(UniqueTopicQueue)}/{Name}: Not enqueuing duplicate topic {message.Topic}");
            return false;
        }
    }

    /// <summary>
    /// Returns dequeued message if one is available.
    /// </summary>
    /// <param name="message">Message.</param>
    public bool TryDequeue([NotNullWhen(true)] out MqttMessage message) {
        if (Messages.TryDequeue(out var queuedMessage)) {
            message = queuedMessage;
            MessageByTopic.TryRemove(queuedMessage.Topic, out _);
            return true;
        } else {
            message = null!;
            return false;
        }
    }

}
