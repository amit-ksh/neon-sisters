using System;
using System.Collections.Generic;
using System.Globalization;

namespace NeonSisters.Core;

/// <summary>Switches given after "--" on the command line (docs/TECH_DESIGN.md section 7). Unknown switches are ignored.</summary>
public sealed class LaunchOptions
{
    public const int DefaultPort = 4242;

    public bool NoSidecar { get; private init; }
    public int Port { get; private init; } = DefaultPort;
    public string? Goto { get; private init; }
    public string? Sister { get; private init; }
    public string? Bot { get; private init; }
    public int? Seed { get; private init; }
    public string? StateLogPath { get; private init; }
    public double BenchSeconds { get; private init; }
    public bool Calm { get; private init; }
    public string? Quality { get; private init; }
    public string? DataDirectory { get; private init; }

    public static LaunchOptions Parse(IReadOnlyList<string> arguments)
    {
        var values = new Dictionary<string, string>(StringComparer.Ordinal);
        for (var index = 0; index < arguments.Count; index++)
        {
            var argument = arguments[index];
            if (!argument.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            var equals = argument.IndexOf('=');
            if (equals > 0)
            {
                values[argument[2..equals]] = argument[(equals + 1)..];
            }
            else if (index + 1 < arguments.Count && !arguments[index + 1].StartsWith("--", StringComparison.Ordinal))
            {
                values[argument[2..]] = arguments[++index];
            }
            else
            {
                values[argument[2..]] = "";
            }
        }

        return new LaunchOptions
        {
            NoSidecar = values.ContainsKey("no-sidecar"),
            Port = Number(values, "port") is { } port and > 0 and < 65536 ? (int)port : DefaultPort,
            Goto = Text(values, "goto"),
            Sister = Text(values, "sister"),
            Bot = Text(values, "bot"),
            Seed = Number(values, "seed") is { } seed and >= int.MinValue and <= int.MaxValue ? (int)seed : null,
            StateLogPath = Text(values, "state-log"),
            BenchSeconds = Number(values, "bench") is { } bench and > 0 ? bench : 0,
            Calm = values.ContainsKey("calm"),
            Quality = Text(values, "quality"),
            DataDirectory = Text(values, "data-dir")
        };
    }

    private static string? Text(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value) && value.Length > 0 ? value : null;

    private static double? Number(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var value)
        && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
        && double.IsFinite(number)
            ? number
            : null;
}
