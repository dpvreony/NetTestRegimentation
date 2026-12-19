// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NetTestRegimentation.XUnit.Logging;
using Xunit;

namespace NetTestRegimentation.UnitTests
{
    /// <summary>
    /// Tests for per-test log buffering.
    /// </summary>
    public sealed class TestLoggerTest
    {
        /// <summary>
        /// Verifies discarded entries are cleared exactly once.
        /// </summary>
        [Fact]
        public void BufferedEntriesAreDiscardedExactlyOnce()
        {
            using var logger = new TestLogger(new TestLoggerOptions());
            logger.BeginBuffering();

            var first = logger.CreateLogger("First");
            var second = logger.CreateLogger("Second");
            first.Log(LogLevel.Information, default, "First message", null, static (state, exception) => state);
            second.Log(LogLevel.Information, default, "Second message", null, static (state, exception) => state);

            Assert.Equal(2, logger.LogEntries.Count);

            logger.DiscardBufferedEntries();
            logger.DiscardBufferedEntries();

            Assert.Empty(logger.LogEntries);
        }

        /// <summary>
        /// Verifies buffered entries preserve order and flush once.
        /// </summary>
        [Fact]
        public void BufferedEntriesPreserveOrderAndFlushExactlyOnce()
        {
            using var logger = new TestLogger(new TestLoggerOptions());
            var output = new RecordingOutputHelper();
            logger.BeginBuffering();

            var testLogger = logger.CreateLogger("Test");
            testLogger.Log(LogLevel.Information, default, "First", null, static (state, exception) => state);
            testLogger.Log(LogLevel.Information, default, "Second", null, static (state, exception) => state);

            logger.FlushBufferedEntries(output, "Test failure");
            logger.FlushBufferedEntries(output, "Test failure");

            Assert.Equal(3, output.Lines.Count);
            Assert.Equal("Test failure", output.Lines[0]);
            Assert.Contains("First", output.Lines[1], StringComparison.Ordinal);
            Assert.Contains("Second", output.Lines[2], StringComparison.Ordinal);
        }

        /// <summary>
        /// Verifies concurrent logging does not lose entries.
        /// </summary>
        /// <returns>A task that completes after concurrent logging finishes.</returns>
        [Fact]
        public async Task ConcurrentLoggingDoesNotLoseEntries()
        {
            using var logger = new TestLogger(new TestLoggerOptions());
            logger.BeginBuffering();
            var log = logger.CreateLogger("Concurrent");

            var tasks = new Task[20];
            for (var index = 0; index < tasks.Length; index++)
            {
                var message = index.ToString(CultureInfo.InvariantCulture);
                tasks[index] = Task.Run(
                    () => log.Log(LogLevel.Information, default, message, null, static (state, exception) => state),
                    TestContext.Current.CancellationToken);
            }

            await Task.WhenAll(tasks);

            Assert.Equal(tasks.Length, logger.LogEntries.Count);
        }

        private sealed class RecordingOutputHelper : ITestOutputHelper
        {
            public List<string> Lines { get; } = new List<string>();

            public string Output => string.Join(Environment.NewLine, Lines);

            public void Write(string message)
            {
            }

            public void Write(string format, params object[] args)
            {
            }

            public void WriteLine(string message)
            {
                Lines.Add(message);
            }

            public void WriteLine(string format, params object[] args)
            {
                Lines.Add(string.Format(CultureInfo.InvariantCulture, format, args));
            }
        }
    }
}
