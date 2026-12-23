namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;

/// <summary>
/// Device configuration
/// https://www.home-assistant.io/integrations/mqtt/#device-configuration
/// </summary>
public abstract class HAMqttDevice {

    /// <summary>
    /// Creates a new device
    /// </summary>
    /// <param name="information">Device information.</param>
    public HAMqttDevice(HAMqttDeviceInformation information) {
        Information = information;
    }

    protected HAMqttDeviceInformation Information { get; }

    /// <summary>
    /// Gets device unique identifier.
    /// </summary>
    public string UniqueIdentifier => Information.UniqueIdentifierBase + "_device";

    /// <summary>
    /// Gets device name.
    /// </summary>
    public string Name => Information.Name;

    /// <summary>
    /// Gets device manufacturer.
    /// </summary>
    public string Manufacturer => Information.Manufacturer;

    /// <summary>
    /// Gets device model.
    /// </summary>
    public string Model => Information.Model;


    /// <summary>
    /// Returns JSON information for each sensor.
    /// </summary>
    internal abstract HAMqttMessage[] GetSensorMqttMessage();


    /// <summary>
    /// Returns string representation.
    /// </summary>
    public override string ToString() {
        return UniqueIdentifier + " " + Name;
    }

}
