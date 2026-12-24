namespace LocalHub2Mqtt;

using System;
using System.Diagnostics;

[DebuggerDisplay("YoLink {ID} {Name} ({Type})")]
/// <summary>
/// YoLink device information.
/// </summary>
public sealed class YLDeviceInformation {

    /// <summary>
    /// Create new instance.
    /// </summary>
    public YLDeviceInformation(string id, string token, string name, string type, bool? hasBattery) {
        ID = id;
        Token = token;
        Name = name;
        Type = type;
        HasBattery = hasBattery;
    }


    /// <summary>
    /// Gets YoLink device ID.
    /// </summary>
    public string ID { get; }

    /// <summary>
    /// Gets YoLink device token
    /// </summary>
    public string Token { get; }

    /// <summary>
    /// Gets YoLink device name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets YoLink device type.
    /// </summary>
    public string Type { get; }


    /// <summary>
    /// Gets if device has battery.
    /// </summary>
    public bool? HasBattery { get; }

}
