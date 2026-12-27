namespace LocalHub2Mqtt;

using System;
using LocalHub2Mqtt;

/// <summary>
/// Basic device Information used for JSON parsing.
/// </summary>
internal record YoLinkDeviceInformationJson {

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
    /// Returns YoLink device information.
    /// </summary>
    /// <param name="netId">YoLink network ID.</param>
    public YLDeviceInformation AsYoLinkDeviceInformation(string netId) {
        return new YLDeviceInformation(netId, DeviceId, Token, Name, Type);
    }

    public override string ToString() {
        return $"{DeviceId} {Name} ({Type})";
    }

}
