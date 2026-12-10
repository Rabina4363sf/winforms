// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.

namespace Microsoft.VisualBasic.Logging.Tests;

public class LogTests : FileCleanupTestBase
{
    [Fact]
    public void Properties()
    {
        Log log = new();
        _ = log.TraceSource;
        _ = log.DefaultFileLogWriter;
    }

    [Theory]
    [InlineData(null, SourceLevels.Error, true)]
    [InlineData(null, SourceLevels.Off, false)]
    [InlineData(null, SourceLevels.All, true)]
    [InlineData("ConfiguredSource", SourceLevels.Error, true)]
    [InlineData("ConfiguredSource", SourceLevels.Off, false)]
    [InlineData("ConfiguredSource", SourceLevels.All, true)]
    public void Constructor_ConfiguredSource_PreservesConfiguration(string name, SourceLevels level, bool addListener)
    {
        using StringWriter output = new();
        using TextWriterTraceListener listener = new(output, "ConfiguredListener");
        EventHandler<InitializingTraceSourceEventArgs> initialize = (_, e) =>
        {
            if (e.TraceSource.Name != (name ?? "DefaultSource"))
            {
                return;
            }

            e.TraceSource.Switch.Level = level;
            if (addListener)
            {
                e.TraceSource.Listeners.Add(listener);
            }

            e.WasInitialized = true;
        };

        Log log = null;
        TraceSource.Initializing += initialize;
        try
        {
            log = name is null ? new Log() : new Log(name);

            Assert.Equal(level, log.TraceSource.Switch.Level);
            Assert.Null(log.DefaultFileLogWriter);
            if (addListener)
            {
                Assert.Same(listener, Assert.Single(log.TraceSource.Listeners.Cast<TraceListener>()));
            }
            else
            {
                Assert.Empty(log.TraceSource.Listeners);
            }

            log.WriteEntry("information message");
            log.WriteEntry("error message", TraceEventType.Error);
            log.TraceSource.Flush();

            string messages = output.ToString();
            if (level == SourceLevels.Off)
            {
                Assert.Empty(messages);
            }
            else
            {
                Assert.Contains("error message", messages);
                Assert.Equal(level == SourceLevels.All, messages.Contains("information message"));
            }
        }
        finally
        {
            TraceSource.Initializing -= initialize;
            log?.TraceSource.Close();
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("UnconfiguredSource")]
    public void Constructor_UnconfiguredSource_UsesDefaults(string name)
    {
        Log log = name is null ? new Log() : new Log(name);
        try
        {
            Assert.Equal(SourceLevels.Information, log.TraceSource.Switch.Level);
            Assert.NotNull(log.DefaultFileLogWriter);
            Assert.Equal(2, log.TraceSource.Listeners.Count);
        }
        finally
        {
            log.TraceSource.Close();
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData("UnconfiguredSource")]
    public void Constructor_UnrelatedSourceConfigured_UsesDefaults(string name)
    {
        EventHandler<InitializingTraceSourceEventArgs> initialize = (_, e) =>
        {
            if (e.TraceSource.Name == "OtherSource")
            {
                e.WasInitialized = true;
            }
            else if (e.TraceSource.Name == (name ?? "DefaultSource"))
            {
                TraceSource unrelated = new("OtherSource");
                _ = unrelated.Attributes;
                unrelated.Close();
            }
        };

        Log log = null;
        TraceSource.Initializing += initialize;
        try
        {
            log = name is null ? new Log() : new Log(name);

            Assert.Equal(SourceLevels.Information, log.TraceSource.Switch.Level);
            Assert.NotNull(log.DefaultFileLogWriter);
        }
        finally
        {
            TraceSource.Initializing -= initialize;
            log?.TraceSource.Close();
        }
    }

    [Fact]
    public void Write()
    {
        Log log = new();
        var listener = log.DefaultFileLogWriter;
        listener.Location = LogFileLocation.Custom;
        listener.CustomLocation = GetTestFilePath();

        log.WriteEntry("WriteEntry");
        log.WriteEntry("WriteEntry", severity: TraceEventType.Warning);
        log.WriteEntry("WriteEntry", severity: TraceEventType.Error, id: 3);

        log.WriteException(new ArgumentException());
        log.WriteException(new ArgumentException(), severity: TraceEventType.Warning, additionalInfo: "AdditionalInfo");
        log.WriteException(new ArgumentException(), severity: TraceEventType.Warning, additionalInfo: "AdditionalInfo", id: 6);
    }
}
