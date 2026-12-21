namespace LocalHub2Mqtt;

using System;
using System.CommandLine;
using System.ComponentModel.Design.Serialization;
using System.Formats.Asn1;
using System.Globalization;
using System.Net;
using System.Reflection;
using System.Threading;
using Serilog;
using Serilog.Events;

internal static class App {

    internal static int Main(string[] args) {
        var assemblyName = Assembly.GetExecutingAssembly().GetName();

        var logLevelOption = new Option<string?>("--log-level", "-l") {
            Description = "Debug level [Verbose, Debug, Information, Warning, Error, Fatal]",
            Arity = ArgumentArity.ExactlyOne,
        };

        var localhubIpOption = new Option<string?>("--localhub-ip") {
            Description = "Local Hub IP address",
            Arity = ArgumentArity.ExactlyOne,
        };

        var localhubNetOption = new Option<string?>("--localhub-net") {
            Description = "Local Hub net ID",
            Arity = ArgumentArity.ExactlyOne,
        };

        var localhubClientOption = new Option<string?>("--localhub-client") {
            Description = "Local Hub client ID",
            Arity = ArgumentArity.ExactlyOne,
        };

        var localhubSecretOption = new Option<string?>("--localhub-secret") {
            Description = "Local Hub client secret",
            Arity = ArgumentArity.ExactlyOne,
        };

        var mqttIpOption = new Option<string?>("--mqtt-ip") {
            Description = "Home Assistant MQTT IP address",
            Arity = ArgumentArity.ExactlyOne,
        };

        var mqttUsernameOption = new Option<string?>("--mqtt-username") {
            Description = "Home Assistant MQTT user name",
            Arity = ArgumentArity.ExactlyOne,
        };

        var mqttPasswordOption = new Option<string?>("--mqtt-password") {
            Description = "Home Assistant MQTT password",
            Arity = ArgumentArity.ExactlyOne,
        };

        var rootCommand = new RootCommand(assemblyName.Name ?? "") {
            localhubIpOption,
            localhubNetOption,
            localhubClientOption,
            localhubSecretOption,
            mqttIpOption,
            mqttUsernameOption,
            mqttPasswordOption,
            logLevelOption,
        };

        var parseResult = rootCommand.Parse(args);

        var logLevel = GetParsedValue(parseResult.GetValue(logLevelOption), "LOG_LEVEL");
        SetupLogging(logLevel);

        Log.Information($"Starting {assemblyName.Name} {assemblyName.Version?.ToString(3)} (LOG_LEVEL={logLevel})");

        var localhubIp = GetParsedValue(parseResult.GetValue(localhubIpOption), "LOCALHUB_IP", default(IPAddress));
        if (localhubIp == null) {
            Log.Error("Cannot determine Local Hub IP (LOCALHUB_IP, --localhub-ip)");
            return 1;
        } else {
            Log.Debug($"LOCALHUB_IP={localhubIp}");
        }

        var localhubNet = GetParsedValue(parseResult.GetValue(localhubNetOption), "LOCALHUB_NET", default(string));
        if (localhubNet == null) {
            Log.Error("Cannot determine Local Hub IP (LOCALHUB_NET, --localhub-net)");
            return 1;
        } else {
            Log.Debug($"LOCALHUB_NET={localhubNet}");
        }

        var localhubClient = GetParsedValue(parseResult.GetValue(localhubClientOption), "LOCALHUB_CLIENT", default(string));
        if (localhubClient == null) {
            Log.Error("Cannot determine Local Hub client ID (LOCALHUB_CLIENT, --localhub-client)");
            return 1;
        } else {
            Log.Debug($"LOCALHUB_CLIENT={localhubClient}");
        }

        var localhubSecret = GetParsedValue(parseResult.GetValue(localhubSecretOption), "LOCALHUB_SECRET", default(string));
        if (localhubSecret == null) {
            Log.Error("Cannot determine Local Hub secret (LOCALHUB_SECRET, --localhub-secret)");
            return 1;
        } else {
            Log.Debug($"LOCALHUB_SECRET=...");
        }

        var mqttIp = GetParsedValue(parseResult.GetValue(mqttIpOption), "HA_MQTT_IP", default(IPAddress));
        if (mqttIp == null) {
            Log.Error("Cannot determine Home Assistant MQTT IP (HA_MQTT_IP, --mqtt-ip)");
            return 1;
        } else {
            Log.Debug($"HA_MQTT_IP={mqttIp}");
        }

        var mqttUserName = GetParsedValue(parseResult.GetValue(mqttUsernameOption), "HA_MQTT_USERNAME", default(string));
        if (mqttUserName == null) {
            Log.Error("Cannot determine Home Assistant MQTT user name (HA_MQTT_USERNAME, --mqtt-username)");
            return 1;
        } else {
            Log.Debug($"HA_MQTT_USERNAME={mqttUserName}");
        }

        var mqttPassword = GetParsedValue(parseResult.GetValue(mqttPasswordOption), "HA_MQTT_PASSWORD", default(string));
        if (mqttPassword == null) {
            Log.Error("Cannot determine Home Assistant MQTT password (HA_MQTT_PASSWORD, --mqtt-password)");
            return 1;
        } else {
            Log.Debug($"HA_MQTT_PASSWORD=...");
        }

        using var engine = new Engine(localhubIp.ToString(), localhubNet, localhubClient, localhubSecret, mqttIp, mqttUserName, mqttPassword);
        engine.Start();

        Console.CancelKeyPress += (sender, e) => {
            Log.Fatal("Ctrl+C received");
            engine.Stop();
        };
        while (true) { Thread.Sleep(1000); }
    }


    private static string? GetParsedValue(string? commandLineValue, string envVariableName, string? defaultValue) {
        var parsedValue = commandLineValue ??= Environment.GetEnvironmentVariable(envVariableName)?.Trim();
        if (!string.IsNullOrWhiteSpace(parsedValue)) {
            return parsedValue;
        }
        return defaultValue;
    }

    private static LogEventLevel GetParsedValue(string? commandLineValue, string envVariableName) {
        var parsedValue = GetParsedValue(commandLineValue, envVariableName, default(string));
        if (!string.IsNullOrWhiteSpace(parsedValue)) {
            if (Enum.TryParse<LogEventLevel>(parsedValue, ignoreCase: true, out var value)) {
                return value;
            }
        }
#if DEBUG
        return LogEventLevel.Verbose;
#else
        return LogEventLevel.Information;
#endif
    }

    private static IPAddress? GetParsedValue(string? commandLineValue, string envVariableName, IPAddress? defaultValue) {
        var parsedValue = commandLineValue ??= Environment.GetEnvironmentVariable(envVariableName)?.Trim();
        if (!string.IsNullOrEmpty(parsedValue)) {
            if (IPAddress.TryParse(parsedValue, out var ip)) {
                return ip;
            } else {
                Log.Warning($"Cannot convert '{envVariableName}' to IP Address");
            }
        }
        return defaultValue;
    }

    public static void SetupLogging(LogEventLevel logLevel) {
        Serilog.Debugging.SelfLog.Enable(Console.Error);
        var logConfig = new LoggerConfiguration()
            .MinimumLevel.Is(logLevel);

        logConfig = logConfig.WriteTo.Console(
            restrictedToMinimumLevel: logLevel,
            standardErrorFromLevel: LogEventLevel.Warning,
            outputTemplate: "{Timestamp:HH:mm:ss.fff} {Level:u1} {Message:lj}{NewLine}{Exception}",
            formatProvider: CultureInfo.InvariantCulture
        );

        Log.Logger = logConfig.CreateLogger();
    }

}
