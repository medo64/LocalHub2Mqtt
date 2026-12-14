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

internal sealed class HomeAssistantMqttThread {

    public HomeAssistantMqttThread(string host, string user, string password) {
        Host = host;
        User = user;
        Password = password;

        Thread = new Thread(Run) {
            Name = "HomeAssistantMqtt",
            IsBackground = true,
        };

        Thread.Start();
    }

    private readonly string Host;
    private readonly int Port = 1883;
    private readonly string User;
    private readonly string Password;

    private readonly Thread Thread;
    private CancellationTokenSource CancellationSource = new();

    private IMqttClient? MqttClient;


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

                    // TODO: Subscribe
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
