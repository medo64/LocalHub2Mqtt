namespace LocalHub2Mqtt;

using System;

/// <summary>
/// YoLink device event arguments.
/// </summary>
public sealed class YoLinkDeviceEventArgs : EventArgs {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="device">Device.</param>
    internal YoLinkDeviceEventArgs(YoLinkDevice device) {
        Device = device;
    }

    /// <summary>
    /// Gets YoLink device.
    /// </summary>
    public YoLinkDevice Device { get; }

}
