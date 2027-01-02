namespace LocalHub2Mqtt;

using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading;
using System.Threading.Tasks;

/// <summary>
/// Sensor value storage.
/// </summary>
public sealed class SensorValue<T> where T : struct {

    /// <summary>
    /// Creates a new instance
    /// </summary>
    public SensorValue()
        : this(unit: "") {
    }

    /// <summary>
    /// Creates a new instance
    /// </summary>
    /// <param name="unit">Unit</param>
    public SensorValue(string unit) {
        Unit = unit;
    }

    private readonly Lock SyncRoot = new();
    private T? HAValue;
    private T? YLValue;


    /// <summary>
    /// Returns value.
    /// </summary>
    public T? GetValue() {
        return TryGetValue(out var value) ? value : null;
    }

    /// <summary>
    /// Returns HA value.
    /// </summary>
    public T? GetHAValue() {
        return TryGetHAValue(out var value) ? value : null;
    }

    /// <summary>
    /// Returns YoLink value.
    /// </summary>
    public T? GetYLValue() {
        return TryGetYLValue(out var value) ? value : null;
    }


    /// <summary>
    /// Returns true if value is not null.
    /// </summary>
    /// <param name="value">Value.</param>
    public bool TryGetValue([NotNullWhen(true)] out T value) {
        lock (SyncRoot) {
            if (LastYLUpdate <= LastHAUpdate) {
                return TryGetYLValue(out value);
            } else {
                return TryGetHAValue(out value);
            }
        }
    }

    /// <summary>
    /// Returns true if value is not null.
    /// </summary>
    /// <param name="value">Value.</param>
    public bool TryGetHAValue([NotNullWhen(true)] out T value) {
        lock (SyncRoot) {
            if ((HAValue is null) || (LastHAUpdate.TotalSeconds > Settings.HAExpireAfter)) {
                value = default(T);
                return false;
            }
            value = HAValue.Value;
            return true;
        }
    }

    /// <summary>
    /// Returns true if value is not null.
    /// </summary>
    /// <param name="value">Value.</param>
    public bool TryGetYLValue([NotNullWhen(true)] out T value) {
        lock (SyncRoot) {
            if (YLValue is null) {
                value = default(T);
                return false;
            }
            value = YLValue.Value;
            return true;
        }
    }


    /// <summary>
    /// Sets value and returns true if there was a change.
    /// Null values are not updated.
    /// </summary>
    /// <param name="newValue">Value to set.</param>
    public bool UpdateHAValue(T? newValue) {
        return SetHAValue(newValue, skipIfNull: true);
    }

    /// <summary>
    /// Sets value and returns true if there was a change.
    /// </summary>
    /// <param name="newValue">Value to set.</param>
    public bool SetHAValue(T? newValue) {
        return SetHAValue(newValue, skipIfNull: false);
    }

    private bool SetHAValue(T? newValue, bool skipIfNull) {
        var hasChanged = false;
        lock (SyncRoot) {
            if (!newValue.HasValue) { return false; }
            hasChanged = !EqualityComparer<T?>.Default.Equals(HAValue, newValue);
            HAValue = newValue;
            LastHAUpdateTime = DateTimeOffset.UtcNow;
            if (hasChanged) { LastHAChangeTime = DateTimeOffset.UtcNow; }
        }
        if (hasChanged) { OnYLValueUpdated(); }
        return hasChanged;
    }


    /// <summary>
    /// Sets value and returns true if there was a change.
    /// Null values are not updated.
    /// </summary>
    /// <param name="newValue">Value to set.</param>
    public bool UpdateYLValue(T? newValue) {
        return SetYLValue(newValue, skipIfNull: true);
    }

    /// <summary>
    /// Sets value and returns true if there was a change.
    /// </summary>
    /// <param name="newValue">Value to set.</param>
    public bool SetYLValue(T? newValue) {
        return SetYLValue(newValue, skipIfNull: false);
    }

    private bool SetYLValue(T? newValue, bool skipIfNull) {
        var hasChanged = false;
        lock (SyncRoot) {
            if (!newValue.HasValue) { return false; }
            hasChanged = !EqualityComparer<T?>.Default.Equals(YLValue, newValue);
            YLValue = newValue;
            LastYLUpdateTime = DateTimeOffset.UtcNow;
            if (hasChanged) { LastYLChangeTime = DateTimeOffset.UtcNow; }
        }
        if (hasChanged) { OnHAValueUpdated(); }
        return hasChanged;
    }


    private DateTimeOffset? LastHAUpdateTime;
    /// <summary>
    /// Gets time passed since the last value update.
    /// This includes instances when value hasn't changed
    /// </summary>
    public TimeSpan LastHAUpdate {
        get {
            lock (SyncRoot) {
                return LastHAUpdateTime is null ? TimeSpan.MaxValue : (DateTimeOffset.UtcNow - LastHAUpdateTime.Value);
            }
        }
    }

    private DateTimeOffset? LastYLUpdateTime;
    /// <summary>
    /// Gets time passed since the last value update.
    /// This includes instances when value hasn't changed
    /// </summary>
    public TimeSpan LastYLUpdate {
        get {
            lock (SyncRoot) {
                return LastYLUpdateTime is null ? TimeSpan.MaxValue : (DateTimeOffset.UtcNow - LastYLUpdateTime.Value);
            }
        }
    }


    private DateTimeOffset? LastHAChangeTime;
    /// <summary>
    /// Gets time passed since the last value change.
    /// </summary>
    public TimeSpan LastHAChange {
        get {
            lock (SyncRoot) {
                return LastHAChangeTime is null ? TimeSpan.MaxValue : (DateTimeOffset.UtcNow - LastHAChangeTime.Value);
            }
        }
    }

    private DateTimeOffset? LastYLChangeTime;
    /// <summary>
    /// Gets time passed since the last value change.
    /// </summary>
    public TimeSpan LastYLChange {
        get {
            lock (SyncRoot) {
                return LastYLChangeTime is null ? TimeSpan.MaxValue : (DateTimeOffset.UtcNow - LastYLChangeTime.Value);
            }
        }
    }


    /// <summary>
    /// Gets measurement unit.
    /// </summary>
    public string Unit { get; }


    /// <summary>
    /// Event triggerend when value is updated.
    /// </summary>
    public event Action<EventArgs>? ValueUpdated;

    /// <summary>
    /// Event triggerend when YL value is updated.
    /// </summary>
    public event Action<EventArgs>? YLValueUpdated;

    /// <summary>
    /// Event triggerend when HA value is updated.
    /// </summary>
    public event Action<EventArgs>? HAValueUpdated;

    private void OnYLValueUpdated() {
        if (Settings.SenorValueEventDelay <= 0) {
            HAValueUpdated?.Invoke(EventArgs.Empty);
            ValueUpdated?.Invoke(EventArgs.Empty);
        } else {
            Task.Delay(Settings.SenorValueEventDelay).ContinueWith(_ => {
                HAValueUpdated?.Invoke(EventArgs.Empty);
                ValueUpdated?.Invoke(EventArgs.Empty);
            }, TaskScheduler.Default);
        }
    }

    private void OnHAValueUpdated() {
        if (Settings.SenorValueEventDelay <= 0) {
            YLValueUpdated?.Invoke(EventArgs.Empty);
            ValueUpdated?.Invoke(EventArgs.Empty);
        } else {
            Task.Delay(Settings.SenorValueEventDelay).ContinueWith(_ => {
                YLValueUpdated?.Invoke(EventArgs.Empty);
                ValueUpdated?.Invoke(EventArgs.Empty);
            }, TaskScheduler.Default);
        }
    }


    /// <summary>
    /// Returns string representation of a value.
    /// </summary>
    public override string ToString() {
        var unit = (((Unit.Length == 0) || !char.IsLetter(Unit[0])) ? "" : " ") + Unit;
        return (GetValue()?.ToString() ?? "?") + unit;
    }

}
