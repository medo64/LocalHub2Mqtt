namespace LocalHub2Mqtt;

using System;

/// <summary>
/// Humidity interface.
/// </summary>
public interface IHumidity {

    /// <summary>
    /// Gets humidity.
    /// </summary>
    public double? Humidity { get; set; }

    /// <summary>
    /// Raised when value updates.
    /// </summary>
    public event Action<EventArgs>? HumidityUpdated;

}
