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
        get { return MqttClient?.IsConnected ?? false; }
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

        while (!cancellationToken.IsCancellationRequested) {
            await RunConnect();
            await RunPublish();
            await RunDeviceRefresh();
            Thread.Sleep(50);
        }

        Log.Debug($"{Thread.Name}: Stopped");
    }


    private int ConnectRetryIn = 0;
    private readonly Stopwatch ConnectRetryTimer = Stopwatch.StartNew();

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
                .WithProtocolVersion(MQTTnet.Formatter.MqttProtocolVersion.V500)
                .WithCleanSession()
                .Build();

            var connectResult = await mqttClient.ConnectAsync(mqttOptions).ConfigureAwait(false);
            if (connectResult.ResultCode == MqttClientConnectResultCode.Success) {
                MqttClient = mqttClient;
                ConnectRetryIn = 0;
                Log.Debug($"{Thread.Name}: Connected to MQTT at {Host}:{Port}");

                MqttClient.ApplicationMessageReceivedAsync += OnApplicationMessageReceivedAsync;

                var topicFilter = $"homeassistant/#";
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
            try {
                await MqttClient.ReconnectAsync();
                if (!MqttClient.IsConnected) {
                    ConnectRetryIn = Math.Min(Math.Max(ConnectRetryIn * 2, 1), 60);
                    Log.Warning($"{Thread.Name}: Failed to reconnect to {Host}:{Port}; retrying in {ConnectRetryIn} seconds");
                }
            } catch (Exception ex) {
                Log.Error(ex, $"{Thread.Name}: Exception reconnecting MQTT");
                Thread.Sleep(500);
            }
        }
    }


    private async Task RunPublish() {
        if (MqttClient?.IsConnected != true) { return; }

        var sw = Stopwatch.StartNew();
        while (PublishQueue.TryDequeue(out var queuedMessage)) {
            var mqttMessage = new MqttApplicationMessageBuilder()
                .WithTopic(queuedMessage.Topic)
                .WithPayload(queuedMessage.Payload)
                .WithQualityOfServiceLevel(MQTTnet.Protocol.MqttQualityOfServiceLevel.AtLeastOnce)
                .Build();
            try {
                await MqttClient.PublishAsync(mqttMessage).ConfigureAwait(false);
                Log.Verbose($"{Thread.Name}: Published topic {queuedMessage.Topic} {queuedMessage.Payload}");
            } catch (Exception ex) {
                Log.Error(ex, $"{Thread.Name}: Exception publishing topic {queuedMessage.Topic}");
                PublishQueue.TryEnqueue(queuedMessage);
                Thread.Sleep(500);
            }

            if (sw.ElapsedMilliseconds > 100) { break; } else { Thread.Sleep(1); }  // limit running time
        }
    }


    private async Task RunDeviceRefresh() {
        if (MqttClient?.IsConnected != true) { return; }

        var sw = Stopwatch.StartNew();
        foreach (var deviceEntry in DevicesById) {
            var device = deviceEntry.Value;
            if (device.LastHAStateUpdate.TotalSeconds < 15) { continue; }  // was updated recently
            device.RefreshLastHAStateUpdate();

            Log.Verbose($"{Thread.Name}: Updating inactive HA {device}");
            foreach (var mqttMessage in device.ComposeHAStateSetMqttMessage()) {
                PublishQueue.TryEnqueue(mqttMessage);
            }
            if (sw.ElapsedMilliseconds > 100) { break; } else { Thread.Sleep(1); }  // limit running time
        }
    }


    private async Task OnApplicationMessageReceivedAsync(MqttApplicationMessageReceivedEventArgs e) {
        var mqttMessage = new HAMqttMessage(e.ApplicationMessage.Topic, e.ApplicationMessage.Payload);
        if ("homeassistant".Equals(mqttMessage.GetTopicPart(0), StringComparison.Ordinal)) {
            var uniqueId = mqttMessage.GetTopicPart(2);
            if ((uniqueId is not null) && uniqueId.StartsWith("localhub2mqtt_")) {
                Log.Verbose($"{Thread.Name}: Received topic {mqttMessage.Topic} {mqttMessage.Payload}");
                var idParts = uniqueId.Split('_');
                if (idParts.Length == 3) {
                    var deviceId = idParts[1];
                    OnMqttMessageReceived(new HAMqttMessageEventArgs(deviceId, mqttMessage));
                }
            }
        }
    }

    private void OnMqttMessageReceived(HAMqttMessageEventArgs e) {
        if (DevicesById.TryGetValue(e.DeviceID, out var curDevice)) {
            foreach (var ylMessage in curDevice.ProcessHAStateUpdate(e.Message)) {
                SendCrossMessage?.Invoke(new YLMqttMessageEventArgs(e.DeviceID, ylMessage));
            }
        }
    }

}
