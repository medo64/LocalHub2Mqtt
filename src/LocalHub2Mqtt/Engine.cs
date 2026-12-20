namespace LocalHub2Mqtt;

using System;
using System.Linq;
using System.Net;
using System.Text.Json;
using System.Threading;
using MQTTnet;
using Serilog;

internal class Engine {

    public Engine(IPAddress localhubIp, string localhubNet, string localhubClient, string localhubSecret, IPAddress mqttIp, string mqttUserName, string mqttPassword) {
        LocalhubIp = localhubIp;
        LocalhubNet = localhubNet;
        LocalhubClient = localhubClient;
        LocalhubSecret = localhubSecret;

        MqttIp = mqttIp;
        MqttUserName = mqttUserName;
        MqttPassword = mqttPassword;

        Thread = new Thread(Run) {
            Name = "Engine",
            IsBackground = true,
        };
    }

    private readonly IPAddress LocalhubIp;
    private readonly string LocalhubNet;
    private readonly string LocalhubClient;
    private readonly string LocalhubSecret;

    private readonly IPAddress MqttIp;
    private readonly string MqttUserName;
    private readonly string MqttPassword;

    private readonly Thread Thread;
    private CancellationTokenSource CancellationSource = new();

    public void Start() {
        if (Thread.IsAlive) { return; }
        Thread.Start();
    }

    public void Stop() {
        CancellationSource.Cancel();
    }


    private void Run() {
        Log.Debug($"{Thread.Name}: Started");

        var yolinkApi = new YoLinkApiThread(LocalhubIp.ToString(), LocalhubClient, LocalhubSecret, LocalhubNet);
        var yolinkMqtt = new YoLinkMqttThread(LocalhubIp.ToString(), LocalhubClient, LocalhubSecret, LocalhubNet);
        var haMqtt = new HomeAssistantMqttThread(MqttIp.ToString(), MqttUserName, MqttPassword);

        yolinkMqtt.ReportMessageReceived += (e) => {
            var topicParts = e.Topic.Split('/', StringSplitOptions.TrimEntries);
            if (topicParts.Length == 4) {
                var deviceId = topicParts[2];
                if (yolinkApi.DevicesById != null) {
                    Log.Debug($"{Thread.Name}: Device {deviceId} message arrived");
                    if (yolinkApi.DevicesById.TryGetValue(deviceId, out var device)) {
                        var json = e.PayloadAsString;
                        Log.Debug($"{Thread.Name}: Device {deviceId} {json}");
                        using var document = JsonDocument.Parse(e.Payload);
                        device.UpdateDevice(topicParts[3], document);
                    } else {
                        Log.Warning($"{Thread.Name}: Cannot find device {deviceId}");
                    }
                } else {
                    Log.Warning($"{Thread.Name}: Empty device ID");
                }
            }
        };

        var cancellationToken = CancellationSource.Token;
        while (!cancellationToken.IsCancellationRequested) {
            foreach (var device in yolinkApi.DevicesById.Values) {
                if (!device.HadStateUpdate) {
                    yolinkMqtt.RequestStateUpdate(device);
                    Thread.Sleep(50);  // to reduce speed a bit
                }
            }

            Thread.Sleep(200);
        }

        yolinkApi.Stop();
        yolinkMqtt.Stop();
        haMqtt.Stop();

        Log.Debug($"{Thread.Name}: Stopped");
    }

}
