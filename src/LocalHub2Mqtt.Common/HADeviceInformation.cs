namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Diagnostics;

/// <summary>
/// Device information.
/// </summary>
[DebuggerDisplay("{Identifier} {Name}")]
public sealed record HADeviceInformation {

    /// <summary>
    /// Creates a new device information.
    /// </summary>
    /// <param name="ylDeviceInformation">YoLink device information.</param>
    public HADeviceInformation(YLDeviceInformation ylDeviceInformation) {
        YLDeviceInformation = ylDeviceInformation;
        Manufacturer = "LocalHub2Mqtt";
    }

    private readonly YLDeviceInformation YLDeviceInformation;


    /// <summary>
    /// Gets unique identifier base that can be used to create device and sensor IDs.
    /// </summary>
    public string UniqueIdentifierBase {
        get { return $"localhub2mqtt_{YLDeviceInformation.ID.ToLowerInvariant()}_{Model.ToLowerInvariant()}"; }
    }

    /// <summary>
    /// Gets device name.
    /// </summary>
    public string Name {
        get { return YLDeviceInformation.Name; }
    }

    /// <summary>
    /// Gets device manufacturer.
    /// </summary>
    public string Manufacturer { get; }
    /// <summary>
    /// Gets device model.
    /// </summary>
    public string Model {
        get { return YLDeviceInformation.Type; }
    }

}
