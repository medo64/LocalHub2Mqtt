namespace LocalHub2Mqtt;

using System;

/// <summary>
/// Switch sensor interface.
/// </summary>
public interface ISwitchState {

    /// <summary>
    /// Gets switch state.
    /// </summary>
    public SwitchState? SwitchState { get; set; }

    /// <summary>
    /// Raised when value updates.
    /// </summary>
    public event Action<EventArgs>? SwitchStateUpdated;

}
