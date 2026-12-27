namespace LocalHub2Mqtt;

using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.Serialization;
using System.Threading;
using Serilog;
using LocalHub2Mqtt;

/// <summary>
/// Connection to YoLink Local Hub.
/// </summary>
public sealed class YoLinkConnection : IDisposable {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="host">Host name.</param>
    /// <param name="netId">Local Hub 'net Id' value.</param>
    /// <param name="clientId">Local Hub API 'Client Id' value.</param>
    /// <param name="secret">Local Hub API 'Client Secret' value.</param>
    public YoLinkConnection(string host, string netId, string clientId, string clientSecret) {
        NetId = netId;

        HttpApiThread = new YoLinkHttpApiThread(host, clientId, clientSecret);
        HttpApiThread.DeviceInformationAdded += OnDeviceInformationAdded;
        HttpApiThread.DeviceInformationRemoved += OnDeviceInformationRemoved;

        MqttApiThread = new YoLinkMqttApiThread(host, clientId, clientSecret, netId);
        MqttApiThread.MessageReceived += OnMqttMessageReceived;

        Thread = new Thread(Run) {
            Name = nameof(YoLinkConnection),
            IsBackground = true,
        };
    }

    private readonly string NetId;

    private readonly YoLinkHttpApiThread HttpApiThread;
    private readonly YoLinkMqttApiThread MqttApiThread;
    private readonly Thread Thread;
    private readonly CancellationTokenSource CancellationSource = new();

    private readonly ConcurrentDictionary<string, Device> DevicesById = new ConcurrentDictionary<string, Device>(StringComparer.OrdinalIgnoreCase);

    private bool? IsAlive;

    /// <summary>
    /// Start connection toward YoLink Local hub.
    /// </summary>
    public void Start() {
        if (IsAlive != null) { throw new InvalidOperationException("Connection has already been established."); }
        Log.Debug("YoLinkConnection: Connecting");
        HttpApiThread.Start();
        MqttApiThread.Start();
        Thread.Start();
        IsAlive = true;
        Log.Information("YoLinkConnection: Connected");
    }

    /// <summary>
    /// Stop connection toward YoLink Local hub.
    /// </summary>
    public void Stop() {
        if (IsAlive != true) { return; }
        Log.Debug("YoLinkConnection: Disconnecting");
        HttpApiThread.Stop();
        MqttApiThread.Stop();
        CancellationSource.Cancel();
        IsAlive = false;
        Log.Information("YoLinkConnection: Disconnected");
    }

    void IDisposable.Dispose() {
        Stop();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Gets if the connection is active.
    /// </summary>
    public bool IsConnected {
        get { return HttpApiThread.IsConnected && MqttApiThread.IsConnected; }
    }


    /// <summary>
    /// Event triggered when device has been added.
    /// </summary>
    public event Action<DeviceEventArgs>? DeviceAdded;

    /// <summary>
    /// Event triggered when device has been removed.
    /// </summary>
    public event Action<DeviceEventArgs>? DeviceRemoved;


    /// <summary>
    /// Event triggered when device for HA needs to be sent.
    /// </summary>
    public event Action<HAMqttMessageEventArgs>? SendCrossMessage;

    /// <summary>
    /// Enqueues message.
    /// </summary>
    /// <param name="message">Message</param>
    public void EnqueueMessage(YLMqttMessage message) {
        MqttApiThread.EnqueueMessage(message);
    }


    private async void Run() {
        Log.Debug($"{Thread.Name}: Started");
        var cancellationToken = CancellationSource.Token;

        var updateTimer = Stopwatch.StartNew();

        while (!cancellationToken.IsCancellationRequested) {
            // update state every minute or so
            if (updateTimer.Elapsed.TotalSeconds >= 15) {
                foreach (var deviceEntry in DevicesById) {
                    var device = deviceEntry.Value;
                    if (device.LastYLStateUpdate.TotalSeconds > 60) {
                        Log.Verbose($"{Thread.Name}: Updating inactive YL {device}");
                        foreach (var mqttMessage in device.ComposeYLStateGetMqttMessage(NetId)) {
                            MqttApiThread.EnqueueMessage(mqttMessage);
                        }
                    }
                }
                updateTimer.Restart();
            }

            // done
            Thread.Sleep(200);
        }

        Log.Debug($"{Thread.Name}: Stopped");
    }


    private void OnDeviceInformationAdded(YoLinkDeviceInformationEventArgs e) {
        var newDevice = Device.Create(e.DeviceInformation);
        DevicesById.TryAdd(newDevice.ID, newDevice);
        Log.Information($"{nameof(YoLinkConnection)}: Added device {newDevice}");
        foreach (var mqttMessage in newDevice.ComposeYLStateGetMqttMessage(NetId)) {
            MqttApiThread.EnqueueMessage(mqttMessage);
        }
        newDevice.HAStateUpdated += (_) => {
            foreach (var mqttMessage in newDevice.ComposeYLStateSetMqttMessage(NetId)) {
                MqttApiThread.EnqueueMessage(mqttMessage);
            }
        };
        DeviceAdded?.Invoke(new DeviceEventArgs(newDevice));
    }

    private void OnDeviceInformationRemoved(YoLinkDeviceInformationEventArgs e) {
        if (DevicesById.TryRemove(e.ID, out var oldDevice)) {
            Log.Information($"{nameof(YoLinkConnection)}: Removed device {oldDevice}");
            DeviceRemoved?.Invoke(new DeviceEventArgs(oldDevice));
        }
    }

    private void OnMqttMessageReceived(YLMqttMessageEventArgs e) {
        if (DevicesById.TryGetValue(e.DeviceID, out var curDevice)) {
            foreach (var haMessage in curDevice.ProcessYLStateUpdate(e.Message)) {
                SendCrossMessage?.Invoke(new HAMqttMessageEventArgs(e.DeviceID, haMessage));
            }
        }
    }

}
