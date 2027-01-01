namespace LocalHub2Mqtt;

using System;
using System.IO;
using Serilog.Events;
using Serilog.Formatting;

public class SerilogAnsiColorFormatter : ITextFormatter {

    public void Format(LogEvent logEvent, TextWriter output) {
        var color = logEvent.Level switch {
            LogEventLevel.Verbose => "\u001b[34m",
            LogEventLevel.Debug => "\u001b[94m",
            LogEventLevel.Information => "\u001b[96m",
            LogEventLevel.Warning => "\u001b[93m",
            LogEventLevel.Error => "\u001b[91m",
            LogEventLevel.Fatal => "\u001b[1;91m",
            _ => "\u001b[0m"
        };
        output.Write(color);

        output.Write($"{logEvent.Timestamp:yyyy-MM-dd HH:mm:ss.fff}");
        output.Write(logEvent.Level switch {
            LogEventLevel.Verbose => " <T> ",
            LogEventLevel.Debug => " <D> ",
            LogEventLevel.Information => " <I> ",
            LogEventLevel.Warning => " <W> ",
            LogEventLevel.Error => " <E> ",
            LogEventLevel.Fatal => " <F> ",
            _ => "<?>",
        });

        logEvent.RenderMessage(output);

        if (logEvent.Exception != null) {
            output.Write("\u001b[31m");
            output.WriteLine();
            output.Write(logEvent.Exception);
        }

        output.Write("\u001b[0m");
        output.WriteLine();
    }
}