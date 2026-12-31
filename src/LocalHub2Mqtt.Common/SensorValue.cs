namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;

/// <summary>
/// Sensor value storage.
/// </summary>
public sealed class SensorValue<T> where T : struct {

    public SensorValue(string unit) {
        Unit = unit;
    }

    private readonly Lock SyncRoot = new();
    private T? Value;


    public bool TryGetValue([NotNullWhen(true)] out T value) {
        lock (SyncRoot) {
            if ((Value is null) || (LastUpdate.TotalSeconds > Settings.HAExpireAfter)) {
                value = default(T);
                return false;
            }
            value = Value.Value;
            return true;
        }
    }

    /// <summary>
    /// Sets value and returns true if there was a change.
    /// Null values are not updated.
    /// </summary>
    /// <param name="newValue">Value to set.</param>
    public bool UpdateValue(T? newValue) {
        return SetValue(newValue, skipIfNull: true);
    }

    /// <summary>
    /// Sets value and returns true if there was a change.
    /// </summary>
    /// <param name="newValue">Value to set.</param>
    public bool SetValue(T? newValue) {
        return SetValue(newValue, skipIfNull: false);
    }

    private bool SetValue(T? newValue, bool skipIfNull) {
        lock (SyncRoot) {
            if (!newValue.HasValue) { return false; }

            var hasChanged = EqualityComparer<T?>.Default.Equals(Value, newValue);
            Value = newValue;
            LastUpdateTime = DateTimeOffset.UtcNow;
            if (hasChanged) { LastChangeTime = DateTimeOffset.UtcNow; }

            return hasChanged;
        }
    }

    private DateTimeOffset? LastUpdateTime;
    /// <summary>
    /// Gets time passed since the last value update.
    /// This includes instances when value hasn't changed
    /// </summary>
    public TimeSpan LastUpdate {
        get {
            lock (SyncRoot) {
                return LastUpdateTime is null ? TimeSpan.MaxValue : (DateTimeOffset.UtcNow - LastUpdateTime.Value);
            }
        }
    }

    private DateTimeOffset? LastChangeTime;
    /// <summary>
    /// Gets time passed since the last value change.
    /// </summary>
    public TimeSpan LastChange {
        get {
            lock (SyncRoot) {
                return LastChangeTime is null ? TimeSpan.MaxValue : (DateTimeOffset.UtcNow - LastChangeTime.Value);
            }
        }
    }


    /// <summary>
    /// Gets measurement unit.
    /// </summary>
    public string Unit { get; }


    /// <summary>
    /// Returns string representation of a value.
    /// </summary>
    public override string ToString() {
        var unit = (((Unit.Length == 0) || !char.IsLetter(Unit[0])) ? "" : " ") + Unit;
        return (Value?.ToString() ?? "?") + unit;
    }

}
