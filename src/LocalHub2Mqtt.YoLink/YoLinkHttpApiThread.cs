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

    public YoLinkHttpApiThread(string host, string clientId, string clientSecret, string netid) {
        Host = host;
        ClientId = clientId;
        ClientSecret = clientSecret;
        NetId = netid;

        Thread = new Thread(Run) {
            Name = "YoLinkHttpApi",
            IsBackground = true,
        };
    }

    private readonly string Host;
    private readonly int Port = 1080;
    private readonly string ClientId;
    private readonly string ClientSecret;
    private readonly string NetId;

    private readonly Thread Thread;
    private readonly CancellationTokenSource CancellationSource = new();
    private readonly Lock SyncRoot = new();
    private readonly HttpClient HttpClient = new();

    private string? AccessToken {
        get { return DateTimeOffset.UtcNow < AccessTokenExpiresAt ? field : null; }
        set;
    }
    private DateTimeOffset AccessTokenExpiresAt { get; set; } = DateTimeOffset.MinValue;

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
        get { return (AccessToken is not null); }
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

        while (!cancellationToken.IsCancellationRequested) {
            await RunTokenRetrieval();
            await RunDeviceRetrieval();
            Thread.Sleep(200);
        }

        Log.Debug($"{Thread.Name}: Stopped");
    }


    private int AccessTokenRetryIn = 0;
    private readonly Stopwatch AccessTokenRetryTimer = Stopwatch.StartNew();

    private async Task RunTokenRetrieval() {  // all token retrieval actions
        if (AccessTokenRetryTimer.Elapsed.TotalSeconds >= AccessTokenRetryIn) {
            Log.Verbose($"{Thread.Name}: Obtaining access token from {Host}:{Port}");

            var url = $"http://{Host}:1080/open/yolink/token";
            var content = new FormUrlEncodedContent(new Dictionary<string, string> {
                ["grant_type"] = "client_credentials",
                ["client_id"] = ClientId,
                ["client_secret"] = ClientSecret
            });

            using var request = new HttpRequestMessage(HttpMethod.Post, url);
            request.Content = content;

            try {
                var utcNow = DateTimeOffset.UtcNow;
                using var response = await HttpClient.SendAsync(request).ConfigureAwait(false);

                if (response.IsSuccessStatusCode) {
                    var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    using var document = JsonDocument.Parse(json);
                    var accessToken = JsonHelpers.GetString(document, "access_token");
                    var expiresIn = JsonHelpers.GetInt32(document, "expires_in");

                    if (accessToken is not null) {
                        AccessToken = accessToken;
                        AccessTokenExpiresAt = (expiresIn is null) || (expiresIn <= 0)
                                             ? utcNow.AddHours(1)  // expires in 1 hour if not specified
                                             : utcNow.AddSeconds(expiresIn.Value);  // use whatever time is specified
                        AccessTokenRetryIn = Math.Max((int)(AccessTokenExpiresAt - DateTimeOffset.UtcNow).TotalSeconds / 2, 60);  // minimum of 60 seconds, but usually half way to expiry
                        Log.Information($"{Thread.Name}: Access token obtained; valid until {AccessTokenExpiresAt.ToLocalTime():yyyy-MM-dd HH:mm:ss}");
                    } else {
                        AccessTokenRetryIn = Math.Min(Math.Max(AccessTokenRetryIn * 2, 1), 60);
                        Log.Debug($"{Thread.Name}: Failed to retrieve access token, retrying in {AccessTokenRetryIn} seconds");
                    }
                    AccessTokenRetryTimer.Restart();
                } else {
                    Log.Error($"{Thread.Name}: Token retrieval failed with {response.StatusCode} {response.ReasonPhrase}");
                }
            } catch (Exception ex) {
                Log.Error(ex, $"{Thread.Name}: Token retrieval exception");
                Thread.Sleep(500);
            }
        }
    }


    private int DevicesRetryIn = 0;
    private readonly Stopwatch DevicesRetryTimer = Stopwatch.StartNew();

    private async Task RunDeviceRetrieval() {
        if (AccessToken == null) { return; }

        if (DevicesRetryTimer.IsRunning && (DevicesRetryTimer.Elapsed.TotalSeconds >= DevicesRetryIn)) {
            Log.Verbose($"{Thread.Name}: Obtaining device list from {Host}:{Port}");
            var newDevicesInfo = await RetrieveDeviceInfo(AccessToken);
            if (newDevicesInfo == null) {
                DevicesRetryIn = Math.Min(Math.Max(DevicesRetryIn * 2, 1), 60);
                DevicesRetryTimer.Restart();
                Log.Debug($"{Thread.Name}: Failed to retrieve devices, retrying in {DevicesRetryIn} seconds");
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
                            DeviceInformationRemoved?.Invoke(new YoLinkDeviceInformationEventArgs(oldDeviceInfo.AsYoLinkDeviceInformation(NetId)));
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
                            DeviceInformationUpdated?.Invoke(new YoLinkDeviceInformationEventArgs(newDeviceInfo.AsYoLinkDeviceInformation(NetId)));
                        } else {
                            Log.Verbose($"{Thread.Name}: No update to device {curDeviceEntry.Value}");
                        }
                    }
                }

                // add new devices
                foreach (var newDeviceInfoEntry in newDeviceInfoById) {
                    var newDeviceInfo = newDeviceInfoEntry.Value;
                    if (!DeviceInfoById.ContainsKey(newDeviceInfoEntry.Key)) {
                        DeviceInfoById.Add(newDeviceInfo.DeviceId, newDeviceInfo);
                        Log.Debug($"{Thread.Name}: Added device information {newDeviceInfo}");
                        DeviceInformationAdded?.Invoke(new YoLinkDeviceInformationEventArgs(newDeviceInfo.AsYoLinkDeviceInformation(NetId)));
                    }
                }

                DevicesRetryTimer.Restart();
                DevicesRetryIn = 60;
            }
        }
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
#if DEBUG
                using var memoryStream = new MemoryStream();
                using (var utf8stream = new Utf8JsonWriter(memoryStream)) {
                    json.WriteTo(utf8stream);
                }
                Log.Verbose($"{Thread.Name}: Received JSON {Encoding.UTF8.GetString(memoryStream.ToArray())}");
#endif

                var deserializedInfos = JsonSerializer.Deserialize<YoLinkDeviceInformationJson[]>(
                     json.RootElement.GetProperty("data").GetProperty("devices").GetRawText(),
                     new JsonSerializerOptions { PropertyNameCaseInsensitive = true }) ?? [];

#if !DEBUG
                return deserializedInfos;
#else
                var filter = Environment.GetEnvironmentVariable("DEVICE_NAME_FILTER");
                var deviceInfos = new List<YoLinkDeviceInformationJson>();
                foreach (var deviceInfo in deserializedInfos) {
                    if ((filter is not null) && !deviceInfo.Name.Contains(filter)) { continue; }
                    deviceInfos.Add(deviceInfo);
                }
                return deviceInfos.ToArray();
#endif
            }
        } catch (Exception ex) {
            Log.Error(ex, $"{Thread.Name}: Cannot retrieve device information");
                Thread.Sleep(500);
        }

        return null;
    }

}
