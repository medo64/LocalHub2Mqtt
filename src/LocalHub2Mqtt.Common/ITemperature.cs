namespace LocalHub2Mqtt;

using System;

/// <summary>
/// Temperature interface.
/// </summary>
public interface ITemperature {

    /// <summary>
    /// Gets temperature.
    /// </summary>
    public double? Temperature { get; set; }

    /// <summary>
    /// Raised when value updates.
    /// </summary>
    public event Action<EventArgs>? TemperatureUpdated;

}
