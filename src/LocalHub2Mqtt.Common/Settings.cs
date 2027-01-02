namespace LocalHub2Mqtt;

using System;

/// <summary>
/// Global settings.
/// </summary>
public static class Settings {

    /// <summary>
    /// Gets if switches and outlets use optimistic updates.
    /// </summary>
    public static bool HAOptimisticUpdates => true;

    /// <summary>
    /// Gets how long can HA sensor retain value.
    /// </summary>
    public static int HAExpireAfter => 300;

    /// <summary>
    /// Gets delay for any sensor value event.
    /// </summary>
    public static int SenorValueEventDelay => 0;

}
