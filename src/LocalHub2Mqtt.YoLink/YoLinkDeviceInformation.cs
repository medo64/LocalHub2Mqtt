namespace LocalHub2Mqtt;

/// <summary>
/// Basic device Information.
/// </summary>
internal record YoLinkDeviceInformation {

    /// <summary>
    /// Gets device ID.
    /// </summary>
    public string DeviceId { get; set; } = "";

    /// <summary>
    /// Gets device name.
    /// </summary>
    public string Name { get; set; } = "";

    /// <summary>
    /// Gets device token.
    /// </summary>
    public string Token { get; set; } = "";

    /// <summary>
    /// Gets device type.
    /// </summary>
    public string Type { get; set; } = "";

    /// <summary>
    /// Gets device EUI.
    /// </summary>
    public string AppEui { get; set; } = "";

    /// <summary>
    /// Returns string representation of the device information.
    /// Used for logging only.
    /// </summary>
    public override string ToString() {
        return DeviceId + " " + Name + " (" + Type + ")";
    }
}
