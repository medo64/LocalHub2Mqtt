namespace LocalHub2Mqtt;

using System;
using LocalHub2Mqtt;

/// <summary>
/// YoLink device event arguments.
/// </summary>
internal sealed class YoLinkDeviceInformationEventArgs : EventArgs {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="deviceInformation">Device information.</param>
    internal YoLinkDeviceInformationEventArgs(YLDeviceInformation deviceInformation) {
        DeviceInformation = deviceInformation;
    }

    /// <summary>
    /// Gets YoLink device.
    /// </summary>
    public YLDeviceInformation DeviceInformation { get; }

    /// <summary>
    /// Gets device ID.
    /// </summary>
    public string ID { get { return DeviceInformation.ID; } }
}
