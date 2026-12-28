namespace LocalHub2Mqtt;

using System;
using System.CommandLine;
using System.Diagnostics;
using System.Globalization;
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

        var localhubHostOption = new Option<string?>("--localhub-host") {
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

        var mqttHostOption = new Option<string?>("--mqtt-host") {
            Description = "Home Assistant MQTT IP address",
            Arity = ArgumentArity.ExactlyOne,
        };

        var mqttPortOption = new Option<string?>("--mqtt-port") {
            Description = "Home Assistant MQTT port",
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
            localhubHostOption,
            localhubNetOption,
            localhubClientOption,
            localhubSecretOption,
            mqttHostOption,
            mqttPortOption,
            mqttUsernameOption,
            mqttPasswordOption,
            logLevelOption,
        };

        var parseResult = rootCommand.Parse(args);

        var logLevel = GetParsedValue(parseResult.GetValue(logLevelOption), "LOG_LEVEL");
        SetupLogging(logLevel);

        Log.Information($"Starting {assemblyName.Name} {assemblyName.Version?.ToString(3)} (LOG_LEVEL={logLevel})");

        var localhubHost = GetParsedValue(parseResult.GetValue(localhubHostOption), "LOCALHUB_HOST", default(string));
        if (string.IsNullOrEmpty(localhubHost)) {
            Log.Error("Cannot determine Local Hub host (localhub_host, LOCALHUB_HOST, --localhub-host)");
            return 1;
        } else {
            // TODO validate host resolves to IP
            Log.Debug($"LOCALHUB_HOST={localhubHost}");
        }

        var localhubNet = GetParsedValue(parseResult.GetValue(localhubNetOption), "LOCALHUB_NET", default(string));
        if (string.IsNullOrEmpty(localhubNet)) {
            Log.Error("Cannot determine Local Hub net (localhub_net, LOCALHUB_NET, --localhub-net)");
            return 1;
        } else {
            Log.Debug($"LOCALHUB_NET={localhubNet}");
        }

        var localhubClient = GetParsedValue(parseResult.GetValue(localhubClientOption), "LOCALHUB_CLIENT", default(string));
        if (localhubClient == null) {
            Log.Error("Cannot determine Local Hub client ID (localhub_client, LOCALHUB_CLIENT, --localhub-client)");
            return 1;
        } else {
            Log.Debug($"LOCALHUB_CLIENT={localhubClient}");
        }

        var localhubSecret = GetParsedValue(parseResult.GetValue(localhubSecretOption), "LOCALHUB_SECRET", default(string));
        if (localhubSecret == null) {
            Log.Error("Cannot determine Local Hub secret (localhub_secret, LOCALHUB_SECRET, --localhub-secret)");
            return 1;
        } else {
            Log.Debug($"LOCALHUB_SECRET=...");
        }

        var mqttHost = GetParsedValue(parseResult.GetValue(mqttHostOption), "HA_MQTT_HOST", default(string));
        if (string.IsNullOrEmpty(mqttHost)) {
            Log.Error("Cannot determine Home Assistant MQTT host (ha_mqtt_host, HA_MQTT_HOST, --mqtt-host)");
            return 1;
        } else {
            // TODO validate host resolves to IP
            Log.Debug($"HA_MQTT_HOST={mqttHost}");
        }

        var mqttPort = GetParsedValue(parseResult.GetValue(mqttPortOption), "HA_MQTT_PORT", 1883);
        if ((mqttPort is null) || (mqttPort is <= 0 or > 65535)) {
            Log.Error("Cannot determine Home Assistant MQTT port (ha_mqtt_port, HA_MQTT_PORT, --mqtt-port)");
            return 1;
        } else {
            Log.Debug($"HA_MQTT_PORT={mqttPort}");
        }

        var mqttUserName = GetParsedValue(parseResult.GetValue(mqttUsernameOption), "HA_MQTT_USERNAME", default(string));
        if (mqttUserName == null) {
            Log.Error("Cannot determine Home Assistant MQTT user name (ha_mqtt_user, HA_MQTT_USERNAME, --mqtt-username)");
            return 1;
        } else {
            Log.Debug($"HA_MQTT_USERNAME={mqttUserName}");
        }

        var mqttPassword = GetParsedValue(parseResult.GetValue(mqttPasswordOption), "HA_MQTT_PASSWORD", default(string));
        if (mqttPassword == null) {
            Log.Error("Cannot determine Home Assistant MQTT password (ha_mqtt_password, HA_MQTT_PASSWORD, --mqtt-password)");
            return 1;
        } else {
            Log.Debug($"HA_MQTT_PASSWORD=...");
        }

        using var engine = new Engine(localhubHost.ToString(), localhubNet, localhubClient, localhubSecret, mqttHost, mqttPort.Value, mqttUserName, mqttPassword);
        engine.Start();

        Console.CancelKeyPress += (sender, e) => {
            Log.Fatal("Ctrl+C received; exiting");
            engine.Stop();
        };

        var sw = Stopwatch.StartNew();
        while (!engine.IsConnected) {  // try to connect for 2 minutes
            if (sw.Elapsed.TotalSeconds > 60) {
                Log.Fatal("Didn't connect within 1 minute; exiting.");
                engine.Stop();
                Environment.Exit(2);
            }
            Thread.Sleep(1000);
        }

        while (true) { Thread.Sleep(1000); }  // loop forever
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
        if (!string.IsNullOrWhiteSpace(parsedValue)) {  // check only the first letter
            if (parsedValue.StartsWith("F", StringComparison.OrdinalIgnoreCase)) {
                return LogEventLevel.Fatal;
            } else if (parsedValue.StartsWith("E", StringComparison.OrdinalIgnoreCase)) {
                return LogEventLevel.Error;
            } else if (parsedValue.StartsWith("W", StringComparison.OrdinalIgnoreCase)) {
                return LogEventLevel.Warning;
            } else if (parsedValue.StartsWith("I", StringComparison.OrdinalIgnoreCase)) {
                return LogEventLevel.Information;
            } else if (parsedValue.StartsWith("D", StringComparison.OrdinalIgnoreCase)) {
                return LogEventLevel.Debug;
            } else if (parsedValue.StartsWith("V", StringComparison.OrdinalIgnoreCase) || parsedValue.StartsWith("T", StringComparison.OrdinalIgnoreCase)) {
                return LogEventLevel.Verbose;
            }
        }
#if DEBUG
        return LogEventLevel.Verbose;
#else
        return LogEventLevel.Information;
#endif
    }

    private static int? GetParsedValue(string? commandLineValue, string envVariableName, int? defaultValue) {
        var parsedValue = commandLineValue ??= Environment.GetEnvironmentVariable(envVariableName)?.Trim();
        if (!string.IsNullOrEmpty(parsedValue)) {
            if (int.TryParse(parsedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ip)) {
                return ip;
            } else {
                Log.Warning($"Cannot convert '{envVariableName}={parsedValue}' to integer");
            }
        }
        return defaultValue;
    }

    public static void SetupLogging(LogEventLevel logLevel) {
        Serilog.Debugging.SelfLog.Enable(Console.Error);
        var logConfig = new LoggerConfiguration()
            .MinimumLevel.Is(logLevel);

        logConfig = logConfig.WriteTo.Console(
            formatter: new SerilogAnsiColorFormatter(),
            restrictedToMinimumLevel: logLevel,
            standardErrorFromLevel: LogEventLevel.Warning
        );

        Log.Logger = logConfig.CreateLogger();
    }

}
