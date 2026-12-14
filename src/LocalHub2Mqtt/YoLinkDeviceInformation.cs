namespace LocalHub2Mqtt;

internal record YoLinkDeviceInformation {
    public string DeviceId { get; set; } = "";
    public string Name { get; set; } = "";
    public string Token { get; set; } = "";
    public string Type { get; set; } = "";
    public string AppEui { get; set; } = "";
}
