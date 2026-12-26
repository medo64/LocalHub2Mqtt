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
    /// <returns></returns>
    public YLDeviceInformation AsYoLinkDeviceInformation() {
        var hasBattery = Type switch {
            "DoorSensor" => true,
            "Dimmer" => true,
            "LeakSensor" => true,
            "MotionSensor" => true,
            "Outlet" => false,
            "Switch" => false,
            "THSensor" => true,
            "VibrationSensor" => true,
            _ => default(bool?),
        };
        return new YLDeviceInformation(DeviceId, Token, Name, Type, hasBattery);
    }

    public override string ToString() {
        return $"{DeviceId} {Name} ({Type})";
    }

}
