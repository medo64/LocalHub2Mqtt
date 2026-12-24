namespace LocalHub2Mqtt;

using System;

/// <summary>
/// Device device event arguments.
/// </summary>
public sealed class DeviceEventArgs : EventArgs {

    /// <summary>
    /// Creates a new instance.
    /// </summary>
    /// <param name="device">Device.</param>
    public DeviceEventArgs(Device device) {
        Device = device;
    }


    /// <summary>
    /// Gets YoLink device.
    /// </summary>
    public Device Device { get; }


    /// <summary>
    /// Gets device ID.
    /// </summary>
    public string ID { get { return Device.ID; } }

}
