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
    public event Action<YLMqttMessageEventArgs>? MessageReceived;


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
        get { return MqttClient?.IsConnected ?? false; }
    }

    /// <summary>
    /// Enqueues publish message.
    /// </summary>
    /// <param name="message">Message to send.</param>
    public void EnqueueMessage(MqttMessage message) {
        PublishQueue.TryEnqueue(message);
    }


    private async void Run() {
        Log.Debug($"{Thread.Name}: Started");
        var cancellationToken = CancellationSource.Token;

        while (!cancellationToken.IsCancellationRequested) {
            await RunConnect();
            await RunPublish();
            Thread.Sleep(200);
        }

        Log.Debug($"{Thread.Name}: Stopped");
    }


    public int ConnectRetryIn = 0;
    public readonly Stopwatch ConnectRetryTimer = Stopwatch.StartNew();

    private async Task RunConnect() {
        if (MqttClient?.IsConnected == true) { return; }
        if (ConnectRetryTimer.Elapsed.TotalSeconds < ConnectRetryIn) { return; }

        if (MqttClient is null) {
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
            if (connectResult.ResultCode == MqttClientConnectResultCode.Success) {
                MqttClient = mqttClient;
                ConnectRetryIn = 0;
                Log.Debug($"{Thread.Name}: Connected to MQTT at {Host}:{Port}");

                MqttClient.ApplicationMessageReceivedAsync += OnApplicationMessageReceivedAsync;

                var topicFilter = $"ylsubnet/{NetId}/#";
                Log.Debug($"{Thread.Name}: Subscribing to {topicFilter} at {Host}:{Port}");
                await MqttClient.SubscribeAsync(
                    new MqttTopicFilterBuilder()
                        .WithTopic(topicFilter)
                        .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                        .Build()
                    ).ConfigureAwait(false);
            } else {
                ConnectRetryIn = Math.Min(Math.Max(ConnectRetryIn * 2, 1), 60);
                Log.Warning($"{Thread.Name}: Failed to connect to {Host}:{Port} due to {connectResult}, retrying in {ConnectRetryIn} seconds");
            }
            ConnectRetryTimer.Restart();
        } else {  // was already connected
            await MqttClient.ReconnectAsync();
            if (!MqttClient.IsConnected) {
                ConnectRetryIn = Math.Min(Math.Max(ConnectRetryIn * 2, 1), 60);
                Log.Warning($"{Thread.Name}: Failed to reconnect to {Host}:{Port}; retrying in {ConnectRetryIn} seconds");
            }
        }
    }


    private async Task RunPublish() {
        if (MqttClient?.IsConnected != true) { return; }

        var sw = Stopwatch.StartNew();
        while (PublishQueue.TryDequeue(out var queuedMessage)) {
            var message = new MqttApplicationMessageBuilder()
                .WithTopic(queuedMessage.Topic)
                .WithPayload(queuedMessage.Payload)
                .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce)
                .Build();
            try {
                await MqttClient.PublishAsync(message).ConfigureAwait(false);
                Log.Verbose($"{Thread.Name}: Published topic {queuedMessage.Topic} {queuedMessage.Payload}");
            } catch (Exception ex) {
                Log.Error(ex, $"{Thread.Name}: Exception publishing topic {queuedMessage.Topic}");
                PublishQueue.TryEnqueue(queuedMessage);
                Thread.Sleep(500);
            }

            if (sw.ElapsedMilliseconds > 100) { break; } else { Thread.Sleep(1); }  // limit running time
        }
    }


    private async Task OnApplicationMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs e) {
        var mqttMessage = new YLMqttMessage(e.ApplicationMessage.Topic, e.ApplicationMessage.Payload);
        Log.Verbose($"{Thread.Name}: Received topic {mqttMessage.Topic} {mqttMessage.Payload}");
        if (mqttMessage.Topic.StartsWith("ylsubnet/", StringComparison.Ordinal)) {
            var topicParts = mqttMessage.Topic.Split('/');
            if (topicParts.Length == 4) {
                var deviceID = topicParts[2];
                MessageReceived?.Invoke(new YLMqttMessageEventArgs(deviceID, mqttMessage));
            }
        }
    }

}
