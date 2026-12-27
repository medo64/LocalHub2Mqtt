namespace LocalHub2Mqtt;

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using MQTTnet;
using MQTTnet.Protocol;
using Serilog;

/// <summary>
/// Home Assistant connection.
/// </summary>
public sealed partial class HAMqttConnection : IDisposable {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="host">MQTT server host name.</param>
    /// <param name="user">MQTT server user name.</param>
    /// <param name="password">MQTT server password.</param>
    public HAMqttConnection(string host, string user, string password)
        : this(host, 1883, user, password) {
    }

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="host">MQTT server host name.</param>
    /// <param name="port">MQTT server port.</param>
    /// <param name="user">MQTT server user name.</param>
    /// <param name="password">MQTT server password.</param>
    public HAMqttConnection(string host, int port, string user, string password) {
        Host = host;
        Port = port;
        User = user;
        Password = password;

        Thread = new Thread(Run) {
            Name = nameof(HAMqttConnection),
            IsBackground = true,
        };
    }

    private readonly string Host;
    private readonly int Port;
    private readonly string User;
    private readonly string Password;

    private readonly Thread Thread;
    private readonly CancellationTokenSource CancellationSource = new();
    private readonly Lock SyncRoot = new();

    private IMqttClient? MqttClient;

    private bool? IsAlive;

    /// <summary>
    /// Start connection toward YoLink Local hub.
    /// </summary>
    public void Start() {
        if (IsAlive != null) { throw new InvalidOperationException("Connection has already been established."); }
        Log.Debug($"{nameof(HAMqttConnection)}: Connecting");
        Thread.Start();
        IsAlive = true;
        Log.Information($"{nameof(HAMqttConnection)}: Connected");
    }

    /// <summary>
    /// Stop connection toward YoLink Local hub.
    /// </summary>
    public void Stop() {
        if (IsAlive != true) { return; }
        Log.Debug($"{nameof(HAMqttConnection)}: Disconnecting");
        CancellationSource.Cancel();
        IsAlive = false;
        Log.Information($"{nameof(HAMqttConnection)}: Disconnected");
    }

    void IDisposable.Dispose() {
        Stop();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Gets if the connection is active.
    /// </summary>
    public bool IsConnected {
        get { lock (SyncRoot) { return field; } }
        private set { lock (SyncRoot) { field = value; } }
    }


    /// <summary>
    /// Event triggered when device for HA needs to be sent.
    /// </summary>
    public event Action<YLMqttMessageEventArgs>? SendCrossMessage;

    /// <summary>
    /// Enqueues message.
    /// </summary>
    /// <param name="message">Message</param>
    public void EnqueueMessage(HAMqttMessage message) {
        PublishQueue.TryEnqueue(message);
    }


    private readonly UniqueTopicQueue PublishQueue = new("HA");

    private async void Run() {
        Log.Debug($"{Thread.Name}: Started");
        var cancellationToken = CancellationSource.Token;

        var mqttClientRetryIn = 0;
        var mqttClientRetryTimer = Stopwatch.StartNew();

        var updateTimer = Stopwatch.StartNew();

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
                    .WithProtocolVersion(MQTTnet.Formatter.MqttProtocolVersion.V500)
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
                        var mqttMessage = new HAMqttMessage(e.ApplicationMessage.Topic, e.ApplicationMessage.Payload);
                        Log.Verbose($"{Thread.Name}: Received topic {mqttMessage.Topic} {mqttMessage.Payload}");
                        if ("homeassistant".Equals(mqttMessage.GetTopicPart(0), StringComparison.Ordinal)) {
                            var uniqueId = mqttMessage.GetTopicPart(2);
                            if ((uniqueId is not null) && uniqueId.StartsWith("localhub2mqtt_")) {
                                var idParts = uniqueId.Split('_');
                                if (idParts.Length == 3) {
                                    var deviceId = idParts[1];
                                    OnMqttMessageReceived(new HAMqttMessageEventArgs(deviceId, mqttMessage));
                                }
                            }
                        }
                        return Task.CompletedTask;
                    };

                    var topicFilter = $"homeassistant/#";
                    Log.Debug($"{Thread.Name}: Subscribing to {topicFilter} at {Host}:{Port}");
                    await MqttClient.SubscribeAsync(
                        new MqttTopicFilterBuilder()
                            .WithTopic(topicFilter)
                            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                            .Build()
                        ).ConfigureAwait(false);
                }
            }

            // pending publish
            if ((MqttClient != null) && MqttClient.IsConnected) {
                while (PublishQueue.TryDequeue(out var queuedMessage)) {
                    var mqttMessage = new MqttApplicationMessageBuilder()
                        .WithTopic(queuedMessage.Topic)
                        .WithPayload(queuedMessage.Payload)
                        .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce)
                        .Build();
                    await MqttClient.PublishAsync(mqttMessage).ConfigureAwait(false);
                    Log.Verbose($"{Thread.Name}: Published topic {queuedMessage.Topic} {queuedMessage.Payload}");
                }
            }

            // update state every minute or so
            if (updateTimer.Elapsed.TotalSeconds >= 15) {
                foreach (var deviceEntry in DevicesById) {
                    var device = deviceEntry.Value;
                    if (device.LastHAStateUpdate.TotalSeconds > 60) {
                        Log.Verbose($"{Thread.Name}: Updating inactive HA {device}");
                        foreach (var mqttMessage in device.ComposeHAStateSetMqttMessage()) {
                            PublishQueue.TryEnqueue(mqttMessage);
                        }
                    }
                }
                updateTimer.Restart();
            }

            // done
            Thread.Sleep(50);
        }

        Log.Debug($"{Thread.Name}: Stopped");
    }

    private void OnMqttMessageReceived(HAMqttMessageEventArgs e) {
        if (DevicesById.TryGetValue(e.DeviceID, out var curDevice)) {
            foreach (var ylMessage in curDevice.ProcessHAStateUpdate(e.Message)) {
                SendCrossMessage?.Invoke(new YLMqttMessageEventArgs(e.DeviceID, ylMessage));
            }
        }
    }

}
