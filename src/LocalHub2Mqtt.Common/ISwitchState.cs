namespace LocalHub2Mqtt;

/// <summary>
/// Switch sensor interface.
/// </summary>
public interface ISwitchState {

    /// <summary>
    /// Gets switch state.
    /// </summary>
    public SwitchState? State { get; }

}
