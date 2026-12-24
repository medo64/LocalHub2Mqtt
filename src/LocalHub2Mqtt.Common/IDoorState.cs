namespace LocalHub2Mqtt;

using System;

/// <summary>
/// Door sensor interface.
/// </summary>
public interface IDoorState {

    /// <summary>
    /// Gets door state.
    /// </summary>
    public DoorState? DoorState { get; }

    /// <summary>
    /// Raised when value updates.
    /// </summary>
    public event Action<EventArgs>? DoorStateUpdated;

}
