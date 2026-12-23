namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Diagnostics;

/// <summary>
/// Device information.
/// </summary>
[DebuggerDisplay("{Identifier} {Name}")]
public sealed record HAMqttDeviceInformation {

    /// <summary>
    /// Creates a new device information.
    /// </summary>
    /// <param name="deviceId">Device identifier.</param>
    /// <param name="name">Device name.</param>
    /// <param name="manufacturer">Device manufacturer.</param>
    /// <param name="model">Device model.</param>
    public HAMqttDeviceInformation(string deviceId, string name, string manufacturer, string model) {
        DeviceId = deviceId;
        Name = name;
        Manufacturer = manufacturer;
        Model = model;
    }

    /// <summary>
    /// Gets device identifier.
    /// </summary>
    private string DeviceId { get; }

    /// <summary>
    /// Gets unique identifier base that can be used to create device and sensor IDs.
    /// </summary>
    public string UniqueIdentifierBase {
        get { return $"localhub2mqtt_{DeviceId.ToLowerInvariant()}_{Model.ToLowerInvariant()}"; }
    }

    /// <summary>
    /// Gets device name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets device manufacturer.
    /// </summary>
    public string Manufacturer { get; }

    /// <summary>
    /// Gets device model.
    /// </summary>
    public string Model { get; }

}
