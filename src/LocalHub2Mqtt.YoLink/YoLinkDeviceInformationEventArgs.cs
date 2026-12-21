namespace LocalHub2Mqtt;

using System;

/// <summary>
/// YoLink device event arguments.
/// </summary>
internal sealed class YoLinkDeviceInformationEventArgs : EventArgs {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="deviceInformation">Device information.</param>
    internal YoLinkDeviceInformationEventArgs(YoLinkDeviceInformation deviceInformation) {
        DeviceInformation = deviceInformation;
    }

    /// <summary>
    /// Gets YoLink device.
    /// </summary>
    public YoLinkDeviceInformation DeviceInformation { get; }

}
