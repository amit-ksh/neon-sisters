using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NeonSisters.Core;

/// <summary>
/// Keeps the sessions in a file. It is written to a temporary file first and then renamed, so a power cut never leaves
/// half a file. A damaged file is set aside and a new one starts. The game goes on whatever the disk does.
/// </summary>
/// <param name="folder">Where the file is.</param>
public sealed class SessionStore(string folder)
{
    public const string FileName = "sessions.json";

    private static readonly JsonSerializerOptions Format = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly string _path = Path.Combine(folder, FileName);

    /// <summary>What went wrong last, for the log of the game. Null when all is well.</summary>
    public string? Problem { get; private set; }

    /// <summary>
    /// There is a file that could neither be read nor set aside. It holds somebody's scores, so nothing is written over it.
    /// </summary>
    public bool HasUnread { get; private set; }

    public IReadOnlyList<SessionRecord> Load()
    {
        Problem = null;
        HasUnread = false;
        try
        {
            return File.Exists(_path) ? Read(File.ReadAllText(_path)) : [];
        }
        catch (JsonException exception)
        {
            var isMoved = Try(PutDamagedAside);
            HasUnread = !isMoved;
            Problem = $"{_path} is damaged{(isMoved ? " and was set aside as .bad" : "")}: {exception.Message}";
        }
        catch (Exception exception) when (IsDiskTrouble(exception))
        {
            HasUnread = true;
            Problem = exception.Message;
        }

        return [];
    }

    /// <summary>Writes the whole log. Sessions in a file that could not be read at the start are taken over first.</summary>
    public bool Save(SessionLog log)
    {
        if (HasUnread)
        {
            log.AddEarlier(Load());
        }

        return Save(log.Sessions);
    }

    public bool Save(IReadOnlyList<SessionRecord> sessions) => !HasUnread && Try(() =>
    {
        Directory.CreateDirectory(folder);
        var temporary = _path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(sessions, Format));
        File.Move(temporary, _path, overwrite: true);
    });

    /// <summary>Puts the file away under the date and time, so the next session starts a new one.</summary>
    public bool SetAside(DateTime now) => Try(() =>
    {
        if (File.Exists(_path))
        {
            File.Move(_path, Path.Combine(folder, $"sessions-{now:yyyyMMdd-HHmmss}.json"), overwrite: true);
        }

        HasUnread = false;
    });

    /// <summary>The newest one is ".bad". Earlier ones keep a number, because they hold scores too.</summary>
    private void PutDamagedAside()
    {
        var bad = _path + ".bad";
        if (File.Exists(bad))
        {
            var number = 1;
            while (File.Exists(bad + number))
            {
                number++;
            }

            File.Move(bad, bad + number);
        }

        File.Move(_path, bad);
    }

    private static List<SessionRecord> Read(string text)
    {
        var sessions = JsonSerializer.Deserialize<List<SessionRecord?>>(text, Format) ?? throw new JsonException("no list");
        return sessions.ConvertAll(session => session is { At.Year: > 1 } && Enum.IsDefined(session.Sister) && Enum.IsDefined(session.Ending)
            ? session
            : throw new JsonException("a session is not complete"));
    }

    private bool Try(Action action)
    {
        try
        {
            action();
            Problem = null;
            return true;
        }
        catch (Exception exception) when (IsDiskTrouble(exception))
        {
            Problem = exception.Message;
            return false;
        }
    }

    private static bool IsDiskTrouble(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException;
}
