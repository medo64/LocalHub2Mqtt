namespace LocalHub2Mqtt;

/// <summary>
/// Door sensor interface.
/// </summary>
public interface IDoorState {

    /// <summary>
    /// Gets door state.
    /// </summary>
    public DoorState? State { get; }

}
