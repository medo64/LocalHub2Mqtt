namespace LocalHub2Mqtt;

using System;
using System.Buffers;
using System.Text;

internal sealed class ReportMessageReceivedEventArgs : EventArgs {

    public ReportMessageReceivedEventArgs(string topic, ReadOnlySequence<byte> payload) {
        Topic = topic;
        Payload = payload;
    }

    public string Topic { get; }
    public ReadOnlySequence<byte> Payload { get; }

    public string PayloadAsString {
        get {
            return Encoding.UTF8.GetString(Payload);
        }
    }

}
