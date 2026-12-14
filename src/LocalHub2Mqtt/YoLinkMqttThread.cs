namespace LocalHub2Mqtt;

using System;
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
using MQTTnet.Protocol;
using Serilog;

internal sealed class YoLinkMqttThread {

    public YoLinkMqttThread(string host, string user, string password, string netId) {
        Host = host;
        User = user;
        Password = password;
        NetId = netId;

        Thread = new Thread(Run) {
            Name = "YolinkMqtt",
            IsBackground = true,
        };

        Thread.Start();
    }

    private readonly string Host;
    private readonly int Port = 18080;
    private readonly string User;
    private readonly string Password;
    private readonly string NetId;

    private readonly Thread Thread;
    private CancellationTokenSource CancellationSource = new();

    private IMqttClient? MqttClient;
    public event Action<ReportMessageReceivedEventArgs>? ReportMessageReceived;


    public void Stop() {
        CancellationSource.Cancel();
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
                    MqttClient = mqttClient;
                    mqttClientRetryTimer.Stop();
                    mqttClientRetryTimer.Reset();
                    mqttClientRetryIn = 0;
                    Log.Debug($"{Thread.Name}: Connected to MQTT at {Host}:{Port}");

                    var topic = $"ylsubnet/{NetId}/#";
                    Log.Debug($"{Thread.Name}: Subscribing to {topic} at {Host}:{Port}");
                    await MqttClient.SubscribeAsync(
                        new MqttTopicFilterBuilder()
                            .WithTopic(topic)
                            .WithQualityOfServiceLevel(MqttQualityOfServiceLevel.AtLeastOnce)
                            .Build()
                        ).ConfigureAwait(false);

                    MqttClient.ApplicationMessageReceivedAsync += (e) => {
                        var topic = e.ApplicationMessage.Topic;
#if DEBUG
                        var json = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);
                        Log.Verbose($"{Thread.Name}: Received topic {topic} {json}");
#else
                        Log.Verbose($"{Thread.Name}: Received topic {topic}");
#endif

                        if (topic.EndsWith("/report") || topic.EndsWith("/response")) {
                            var args = new ReportMessageReceivedEventArgs(topic, e.ApplicationMessage.Payload);
                            ReportMessageReceived?.Invoke(args);
                        }

                        return Task.CompletedTask;
                    };

                }
            }

            Thread.Sleep(200);
        }

        Log.Debug($"{Thread.Name}: Stopped");
    }

    public void RequestStateUpdate(YoLinkDevice device) {
        device.RequestStateUpdate(MqttClient);
    }

}
