namespace LocalHub2Mqtt;

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Serilog;

internal sealed class YoLinkHttpApiThread {

    public YoLinkHttpApiThread(string host, string clientId, string clientSecret) {
        Host = host;
        ClientId = clientId;
        ClientSecret = clientSecret;

        Thread = new Thread(Run) {
            Name = "YoLinkHttpApi",
            IsBackground = true,
        };
    }

    private readonly string Host;
    private readonly int Port = 1080;
    private readonly string ClientId;
    private readonly string ClientSecret;

    private readonly Thread Thread;
    private readonly CancellationTokenSource CancellationSource = new();
    private readonly Lock SyncRoot = new();
    private readonly HttpClient HttpClient = new();

    private string? AccessToken;
    private Dictionary<string, YoLinkDeviceInformationJson> DeviceInfoById = new Dictionary<string, YoLinkDeviceInformationJson>(StringComparer.OrdinalIgnoreCase);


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
    /// Event triggered when device has been added.
    /// </summary>
    public event Action<YoLinkDeviceInformationEventArgs>? DeviceInformationAdded;

    /// <summary>
    /// Event triggered when device has been removed.
    /// </summary>
    public event Action<YoLinkDeviceInformationEventArgs>? DeviceInformationRemoved;

    /// <summary>
    /// Event triggered when device has been updated.
    /// </summary>
    public event Action<YoLinkDeviceInformationEventArgs>? DeviceInformationUpdated;



    private async void Run() {
        Log.Debug($"{Thread.Name}: Started");
        var cancellationToken = CancellationSource.Token;

        var accessTokenRetryIn = 0;
        var accessTokenRetryTimer = Stopwatch.StartNew();

        var devicesRetryIn = 0;
        var devicesRetryTimer = Stopwatch.StartNew();

        while (!cancellationToken.IsCancellationRequested) {
            // obtain token
            if (accessTokenRetryTimer.IsRunning && (accessTokenRetryTimer.Elapsed.TotalSeconds >= accessTokenRetryIn)) {
                Log.Verbose($"{Thread.Name}: Obtaining access token from {Host}:{Port}");
                var accessToken = await RetrieveToken();
                if (accessToken == null) {
                    accessTokenRetryIn = Math.Min(Math.Max(accessTokenRetryIn * 2, 1), 60);
                    accessTokenRetryTimer.Restart();
                    Log.Debug($"{Thread.Name}: Failed to retrieve access token, retrying in {accessTokenRetryIn} seconds");
                } else {
                    AccessToken = accessToken;
                    accessTokenRetryTimer.Stop();
                    accessTokenRetryTimer.Reset();
                    accessTokenRetryIn = 0;
                    Log.Debug($"{Thread.Name}: Obtained access token from {Host}:{Port}");
                }
            }

            // obtain devices
            if (AccessToken != null) {
                if (devicesRetryTimer.IsRunning && (devicesRetryTimer.Elapsed.TotalSeconds >= devicesRetryIn)) {
                    Log.Verbose($"{Thread.Name}: Obtaining device list from {Host}:{Port}");
                    var newDevicesInfo = await RetrieveDeviceInfo(AccessToken);
                    if (newDevicesInfo == null) {
                        devicesRetryIn = Math.Min(Math.Max(devicesRetryIn * 2, 1), 60);
                        devicesRetryTimer.Restart();
                        Log.Debug($"{Thread.Name}: Failed to retrieve devices, retrying in {devicesRetryIn} seconds");
                    } else {
                        Log.Debug($"{Thread.Name}: Found {newDevicesInfo.Length} devices from {Host}:{Port}");

                        var newDeviceInfoById = new Dictionary<string, YoLinkDeviceInformationJson>();
                        foreach (var newDeviceInfo in newDevicesInfo) {
                            newDeviceInfoById.Add(newDeviceInfo.DeviceId, newDeviceInfo);
                        }

                        // remove old devices
                        var curKeys = DeviceInfoById.Keys;
                        foreach (var key in curKeys) {
                            if (!newDeviceInfoById.ContainsKey(key)) {
                                if (DeviceInfoById.Remove(key, out var oldDeviceInfo)) {
                                    Log.Debug($"{Thread.Name}: Removed device information {oldDeviceInfo}");
                                    DeviceInformationRemoved?.Invoke(new YoLinkDeviceInformationEventArgs(oldDeviceInfo.AsYoLinkDeviceInformation()));
                                }
                            }
                        }

                        // update existing devices
                        foreach (var curDeviceEntry in DeviceInfoById) {
                            if (newDeviceInfoById.TryGetValue(curDeviceEntry.Key, out var newDeviceInfo)) {
                                var curDeviceInfo = curDeviceEntry.Value;
                                if (!curDeviceInfo.Equals(newDeviceInfo)) {
                                    DeviceInfoById[curDeviceEntry.Key] = newDeviceInfo;
                                    Log.Debug($"{Thread.Name}: Updated device information {curDeviceEntry.Value}");
                                    DeviceInformationUpdated?.Invoke(new YoLinkDeviceInformationEventArgs(newDeviceInfo.AsYoLinkDeviceInformation()));
                                } else {
                                    Log.Debug($"{Thread.Name}: No update to device {curDeviceEntry.Value}");
                                }
                            }
                        }

                        // add new devices
                        foreach (var newDeviceInfoEntry in newDeviceInfoById) {
                            var newDeviceInfo = newDeviceInfoEntry.Value;
                            if (!DeviceInfoById.ContainsKey(newDeviceInfoEntry.Key)) {
                                DeviceInfoById.Add(newDeviceInfo.DeviceId, newDeviceInfo);
                                Log.Debug($"{Thread.Name}: Added device information {newDeviceInfo}");
                                DeviceInformationAdded?.Invoke(new YoLinkDeviceInformationEventArgs(newDeviceInfo.AsYoLinkDeviceInformation()));
                            }
                        }

                        devicesRetryTimer.Restart();
                        devicesRetryIn = 60;
                    }
                }
            }

            Thread.Sleep(200);
        }

        Log.Debug($"{Thread.Name}: Stopped");
    }

    private async Task<string?> RetrieveToken() {
        var apiUrl = $"http://{Host}:1080/open/yolink/token";

        var content = new FormUrlEncodedContent(new Dictionary<string, string> {
            ["grant_type"] = "client_credentials",
            ["client_id"] = ClientId,
            ["client_secret"] = ClientSecret
        });

        using var request = new HttpRequestMessage(HttpMethod.Post, apiUrl);
        request.Content = content;

        using var response = await HttpClient.SendAsync(request).ConfigureAwait(false);

        if (response.IsSuccessStatusCode) {
            var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            using var document = JsonDocument.Parse(json);
            var token = document.RootElement.GetProperty("access_token").GetString() ?? "";
            if (!string.IsNullOrEmpty(token)) {
                IsConnected = true;  // TODO: do retries and other stuff
                return token;
            }
        }

        return null;
    }

    private async Task<YoLinkDeviceInformationJson[]?> RetrieveDeviceInfo(string accessToken) {
        var url = $"http://{Host}:1080/open/yolink/v2/api";

        using var request = new HttpRequestMessage(HttpMethod.Post, url);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = JsonContent.Create(new { method = "Home.getDeviceList" });

        try {
            using var response = await HttpClient.SendAsync(request).ConfigureAwait(false);
            if (response.IsSuccessStatusCode) {
                using var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false);
                using var json = await JsonDocument.ParseAsync(stream);
#if DEBUGALT
                using var memoryStream = new MemoryStream();
                using (var utf8stream = new Utf8JsonWriter(memoryStream)) {
                    json.WriteTo(utf8stream);
                }
                Log.Verbose($"{Thread.Name}: Received JSON {Encoding.UTF8.GetString(memoryStream.ToArray())}");
#endif
                return JsonSerializer.Deserialize<YoLinkDeviceInformationJson[]>(
                    json.RootElement.GetProperty("data").GetProperty("devices").GetRawText(),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];
            }
        } catch (Exception ex) {
            Log.Error($"{Thread.Name}: {ex.Message}");
        }

        return null;
    }

}
