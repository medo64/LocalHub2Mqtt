namespace LocalHub2Mqtt;

using System;
using System.Text.Json;

internal static class JsonHelpers {

    public static string? GetString(JsonDocument jsonDocument, params string[] propertyNames) {
        var element = jsonDocument.RootElement;
        foreach (var propertyName in propertyNames) {
            if (!element.TryGetProperty(propertyName, out element)) { return null; }
        }
        return (element.ValueKind == JsonValueKind.String) ? element.GetString() : null;
    }

    public static int? GetInt32(JsonDocument jsonDocument, params string[] propertyNames) {
        var element = jsonDocument.RootElement;
        foreach (var propertyName in propertyNames) {
            if (!element.TryGetProperty(propertyName, out element)) { return null; }
        }
        if (element.TryGetInt32(out var value)) { return value; }
        return null;
    }

    public static double? GetDouble(JsonDocument jsonDocument, params string[] propertyNames) {
        var element = jsonDocument.RootElement;
        foreach (var propertyName in propertyNames) {
            if (!element.TryGetProperty(propertyName, out element)) { return null; }
        }
        if (element.TryGetDouble(out var value)) { return value; }
        return null;
    }

}
