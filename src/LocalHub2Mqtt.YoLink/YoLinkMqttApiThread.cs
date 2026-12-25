namespace LocalHub2Mqtt;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using MQTTnet;
using MQTTnet.Diagnostics.Logger;
using MQTTnet.Protocol;
using Serilog;

internal sealed class YoLinkMqttApiThread {

    public YoLinkMqttApiThread(string host, string user, string password, string netId) {
        Host = host;
        User = user;
        Password = password;
        NetId = netId;

        Thread = new Thread(Run) {
            Name = "YoLinkMqttApi",
            IsBackground = true,
        };
    }

    private readonly string Host;
    private readonly int Port = 18080;
    private readonly string User;
    private readonly string Password;
    private readonly string NetId;

    private readonly Thread Thread;
    private readonly CancellationTokenSource CancellationSource = new();
    private readonly Lock SyncRoot = new();

    private IMqttClient? MqttClient;
    private readonly UniqueTopicQueue PublishQueue = new("YL");

    /// <summary>
    /// Event raised every time message is received.
    /// </summary>
    public event Action<MqttMessageEventArgs>? MessageReceived;


    /// <summary>
    /// Starts thread.
    /// </summary>
    public void Start() {
        Thread.Start();
    }

    /// <summary>
    /// Stops thread.
    /// </summary>
    public void Stop() {
        CancellationSource.Cancel();
    }

    /// <summary>
    /// Gets if the connection is active.
    /// </summary>
    public bool IsConnected {
        get { lock (SyncRoot) { return field; } }
        private set { lock (SyncRoot) { field = value; } }
    }

    /// <summary>
    /// Enqueues publish message.
    /// </summary>
    /// <param name="message">Message to send.</param>
    public void EnqueuePublish(MqttMessage message) {
        PublishQueue.TryEnqueue(message);  // TODO: TryEnqueue and check for duplicates
    }


    private async void Run() {
        Log.Debug($"{Thread.Name}: Started");
        var cancellationToken = CancellationSource.Token;

        var mqttClientRetryIn = 0;
        var mqttClientRetryTimer = Stopwatch.StartNew();

        while (!cancellationToken.IsCancellationRequested) {
            // create client
            if (mqttClientRetryTimer.IsRunning && (mqttClientRetryTimer.Elapsed.TotalSeconds >= mqttClientRetryIn)) {
                Log.Verbose($"{Thread.Name}: Creating MQTT client for {Host}:{Port}");
                var mqttFactory = new MqttClientFactory();
                var mqttClient = mqttFactory.CreateMqttClient();
                var mqttOptions = new MqttClientOptionsBuilder()
                    .WithTcpServer(Host, Port)
                    .WithCredentials(User, Password)
                    .WithClientId($"LocalHub2Mqtt-{Guid.CreateVersion7():N}")
                    .WithProtocolVersion(MQTTnet.Formatter.MqttProtocolVersion.V311)
                    .WithCleanSession()
                    .Build();
                var connectResult = await mqttClient.ConnectAsync(mqttOptions).ConfigureAwait(false);
                if (connectResult.ResultCode != MqttClientConnectResultCode.Success) {
                    mqttClientRetryIn = Math.Min(Math.Max(mqttClientRetryIn * 2, 1), 60);
                    mqttClientRetryTimer.Restart();
                    Log.Debug($"{Thread.Name}: Failed to connect to {Host}:{Port} due to {connectResult}, retrying in {mqttClientRetryIn} seconds");
                } else {
                    IsConnected = true;  // TODO: do retries and other stuff

                    MqttClient = mqttClient;
                    mqttClientRetryTimer.Stop();
                    mqttClientRetryTimer.Reset();
                    mqttClientRetryIn = 0;
                    Log.Debug($"{Thread.Name}: Connected to MQTT at {Host}:{Port}");

                    MqttClient.ApplicationMessageReceivedAsync += (e) => {
                        var mqttMessage = new MqttMessage(e.ApplicationMessage.Topic, e.ApplicationMessage.Payload);
#if DEBUGALT
                        Log.Verbose($"{Thread.Name}: Received topic {mqttMessage.Topic} {mqttMessage.Payload}");
#endif
                        if (mqttMessage.Topic.StartsWith("ylsubnet/", StringComparison.Ordinal)) {
                            var topicParts = mqttMessage.Topic.Split('/');
                            if (topicParts.Length == 4) {
                                var deviceID = topicParts[2];
                                MessageReceived?.Invoke(new MqttMessageEventArgs(deviceID, mqttMessage));
                            }
                        }
                        return Task.CompletedTask;
                    };

                    var topicFilter = $"ylsubnet/{NetId}/#";
                    Log.Debug($"{Thread.Name}: Subscribing to {topicFilter} at {Host}:{Port}");
                    await MqttClient.SubscribeAsync(
                        new MqttTopicFilterBuilder()
                            .WithTopic(topicFilter)
                            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                            .Build()
                        ).ConfigureAwait(false);
                }
            }

            // request updates as needed
            if ((MqttClient != null) && MqttClient.IsConnected) {
                while (PublishQueue.TryDequeue(out var mqttMessage)) {
                    var message = new MqttApplicationMessageBuilder()
                        .WithTopic(mqttMessage.Topic)
                        .WithPayload(mqttMessage.Payload)
                        .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce)
                        .Build();
                    MqttClient.PublishAsync(message).ConfigureAwait(false).GetAwaiter().GetResult();
#if DEBUG
                        Log.Verbose($"{Thread.Name}: Published topic {mqttMessage.Topic} {mqttMessage.Payload}");
#endif
                }
            }

            // done
            Thread.Sleep(200);
        }

        Log.Debug($"{Thread.Name}: Stopped");
    }

}
