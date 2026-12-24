using System;
using System.IO;
using System.Linq;
using NeonSisters.Core;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public sealed class SessionStoreTests : IDisposable
{
    private static readonly SessionRecord[] Sessions =
    [
        new(1200, SisterId.Tansy, SessionOutcome.Victory, new DateTime(2027, 3, 5, 10, 1, 2), "ABC"),
        new(0, SisterId.Oda, SessionOutcome.KnockedOut, new DateTime(2027, 3, 5, 10, 4, 0))
    ];

    private readonly string _folder = Path.Combine(Path.GetTempPath(), "neon-sisters-tests-" + Guid.NewGuid().ToString("N"));
    private readonly SessionStore _store;

    public SessionStoreTests() => _store = new SessionStore(_folder);

    private string FilePath => Path.Combine(_folder, SessionStore.FileName);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void WhatIsSavedComesBackAfterARestart()
    {
        Assert.Empty(_store.Load());
        Assert.Null(_store.Problem);
        Assert.True(_store.Save(Sessions));
        Assert.Equal(Sessions, new SessionStore(_folder).Load());
        // Nothing half-written is left.
        Assert.Equal([FilePath], Directory.GetFiles(_folder));
    }

    [Fact]
    public void ThePlayerCanReadTheFile()
    {
        _store.Save(Sessions);
        var text = File.ReadAllText(FilePath);
        Assert.Contains("\"sister\": \"Tansy\"", text);
        Assert.Contains("\"ending\": \"KnockedOut\"", text);
    }

    /// <summary>The power goes while the new file is written: the old one is still whole.</summary>
    [Fact]
    public void AHalfWrittenTemporaryFileDoesNoHarm()
    {
        _store.Save(Sessions);
        File.WriteAllText(FilePath + ".tmp", "[{\"sco");
        Assert.Equal(Sessions, _store.Load());
        Assert.True(_store.Save(Sessions[..1]));
        Assert.Equal(Sessions[..1], _store.Load());
    }

    [Fact]
    public void WhenWritingFailsTheOldFileStays()
    {
        _store.Save(Sessions);
        // A folder is where the temporary file should go.
        Directory.CreateDirectory(FilePath + ".tmp");
        Assert.False(_store.Save(Sessions[..1]));
        Assert.NotNull(_store.Problem);
        Assert.Equal(Sessions, _store.Load());
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[null]")]
    [InlineData("[{\"score\":")]
    [InlineData("{\"score\":1}")]
    [InlineData("[{\"score\":1}]")]
    [InlineData("[{\"score\":1,\"sister\":\"Nobody\",\"ending\":\"Victory\",\"at\":\"2027-03-05T10:00:00\"}]")]
    [InlineData("[{\"score\":1,\"sister\":\"Oda\",\"ending\":9,\"at\":\"2027-03-05T10:00:00\"}]")]
    [InlineData("[{\"score\":1,\"sister\":7,\"ending\":\"Victory\",\"at\":\"2027-03-05T10:00:00\"}]")]
    public void ADamagedFileIsSetAsideAndANewOneStarts(string text)
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath + ".bad", "from an earlier accident");
        File.WriteAllText(FilePath, text);
        Assert.Empty(_store.Load());
        Assert.Contains("damaged", _store.Problem);
        Assert.False(File.Exists(FilePath));
        Assert.Equal(text, File.ReadAllText(FilePath + ".bad"));
        Assert.Equal("from an earlier accident", File.ReadAllText(FilePath + ".bad1"));
        Assert.True(_store.Save(Sessions));
        Assert.Equal(Sessions, _store.Load());
    }

    [Fact]
    public void AnEmptiedBoardKeepsTheOldFile()
    {
        _store.Save(Sessions);
        Assert.True(_store.SetAside(new DateTime(2027, 3, 5, 18, 30, 9)));
        Assert.Empty(_store.Load());
        var kept = Path.Combine(_folder, "sessions-20270305-183009.json");
        Assert.Equal([kept], Directory.GetFiles(_folder));
        Assert.Contains("ABC", File.ReadAllText(kept));
        // Nothing to put away is no problem.
        Assert.True(_store.SetAside(new DateTime(2027, 3, 5, 18, 30, 20)));
        Assert.Single(Directory.GetFiles(_folder));
    }

    [Fact]
    public void AFileInUseIsNoReasonToCrash()
    {
        _store.Save(Sessions);
        using (File.Open(FilePath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            Assert.Empty(_store.Load());
            Assert.NotNull(_store.Problem);
            Assert.False(_store.Save(Sessions.Take(1).ToArray()));
        }

        Assert.Equal(Sessions, _store.Load());
    }

    [Fact]
    public void AFileThatCouldNotBeReadAtTheStartIsTakenOverByTheNextFight()
    {
        _store.Save(Sessions[..1]);
        var log = new SessionLog();
        using (File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            log.Load(_store.Load());
            Assert.True(_store.HasUnread);
            log.Add(Sessions[1]);
            Assert.False(_store.Save(log));
        }

        Assert.True(_store.Save(log));
        Assert.Null(_store.Problem);
        Assert.Equal(Sessions, log.Sessions);
        Assert.Equal(Sessions, new SessionStore(_folder).Load());
        // Taken over once, not every time.
        Assert.True(_store.Save(log));
        Assert.Equal(Sessions, log.Sessions);
    }

    [Fact]
    public void ADamagedFileThatCannotBeSetAsideIsNeverOverwritten()
    {
        Directory.CreateDirectory(_folder);
        File.WriteAllText(FilePath, "[{\"score\":1,\"broken");
        var log = new SessionLog();
        using (File.Open(FilePath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            log.Load(_store.Load());
            Assert.True(_store.HasUnread);
        }

        Assert.False(_store.Save(Sessions));
        log.Add(Sessions[0]);
        Assert.True(_store.Save(log));
        Assert.True(File.Exists(FilePath + ".bad"));
        Assert.Equal(Sessions[..1], _store.Load());
    }

    [Fact]
    public void ASavedFileEndsTheWarning()
    {
        _store.Save(Sessions);
        Directory.CreateDirectory(FilePath + ".tmp");
        Assert.False(_store.Save(Sessions));
        Directory.Delete(FilePath + ".tmp");
        Assert.True(_store.Save(Sessions));
        Assert.Null(_store.Problem);
    }
}
