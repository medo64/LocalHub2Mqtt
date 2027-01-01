namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using Serilog;

/// <summary>
/// Message queue without duplicates
/// </summary>
public sealed class UniqueTopicQueue {

    public UniqueTopicQueue(string name) {
        Name = name;
    }

    private readonly string Name;
    private readonly Lock SyncRoot = new();
    private readonly LinkedList<MqttMessage> Messages = new();


    /// <summary>
    /// Try enqueuing the new message.
    /// </summary>
    /// <param name="message">Message.</param>
    public bool TryEnqueue(MqttMessage message) {
        lock (SyncRoot) {
            var item = Messages.First;
            while (item is not null) {
                if (item.Value.Topic.Equals(message.Topic, StringComparison.Ordinal)) {
                    Log.Verbose($"{nameof(UniqueTopicQueue)}/{Name}: Enqueuing topic {message.Topic} ({Messages.Count} pending)");
                    item.Value = message;  // replace item with the same topic that is already enqueued
                    return true;
                }
                item = item.Next;
            }

            Log.Verbose($"{nameof(UniqueTopicQueue)}/{Name}: Enqueuing topic {message.Topic} ({Messages.Count} already pending)");
            Messages.AddLast(message);
            return true;
        }
    }

    /// <summary>
    /// Returns dequeued message if one is available.
    /// </summary>
    /// <param name="message">Message.</param>
    public bool TryDequeue([NotNullWhen(true)] out MqttMessage message) {
        lock (SyncRoot) {
            if (Messages.First is null) {
                message = null!;
                return false;
            }

            message = Messages.First.Value;
            Messages.RemoveFirst();
            Log.Verbose($"{nameof(UniqueTopicQueue)}/{Name}: Dequeuing topic {message.Topic} ({Messages.Count} still pending)");
            return true;
        }
    }

}
