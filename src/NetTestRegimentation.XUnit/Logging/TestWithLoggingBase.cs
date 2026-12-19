// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using Microsoft.Extensions.Logging;
using Xunit;

namespace NetTestRegimentation.XUnit.Logging
{
    /// <summary>
    /// Base class for tests that require logging.
    /// </summary>
    public abstract class TestWithLoggingBase : ITrackTestExecution
    {
        private readonly object _statusLock = new();
        private readonly ITestOutputHelper _output;
        private TestExecutionStatus _status = TestExecutionStatus.NotStarted;

        /// <summary>
        /// Initializes a new instance of the <see cref="TestWithLoggingBase"/> class.
        /// </summary>
        /// <param name="output">XUnit Test Output Helper.</param>
        protected TestWithLoggingBase(ITestOutputHelper output)
        {
            _output = output ?? throw new ArgumentNullException(nameof(output));
            LoggerFactory = new TestLogger(output);
            Logger = LoggerFactory.CreateLogger(GetType());

            if (ContinuousIntegrationConfiguration.IsEnabled)
            {
                LoggerFactory.BeginBuffering();
            }
        }

        /// <inheritdoc/>
        public TestExecutionStatus Status
        {
            get
            {
                lock (_statusLock)
                {
                    return _status;
                }
            }
        }

        /// <summary>
        /// Gets the logger.
        /// </summary>
        protected ILogger Logger { get; }

        /// <summary>
        /// Gets the test logger factory.
        /// </summary>
        protected TestLogger LoggerFactory { get; }

        /// <inheritdoc/>
        void ITrackTestExecution.OnTestStarting()
        {
            lock (_statusLock)
            {
                _status = TestExecutionStatus.Running;
            }

            if (ContinuousIntegrationConfiguration.IsEnabled)
            {
                LoggerFactory.BeginBuffering();
            }
        }

        /// <inheritdoc/>
        void ITrackTestExecution.OnTestFinished(TestExecutionStatus status)
        {
            lock (_statusLock)
            {
                _status = status;
            }

            if (!ContinuousIntegrationConfiguration.IsEnabled)
            {
                return;
            }

            if (status == TestExecutionStatus.Failed)
            {
                LoggerFactory.FlushBufferedEntries(
                    _output,
                    "Buffered log output flushed because the test failed.");
            }
            else
            {
                LoggerFactory.DiscardBufferedEntries();
            }
        }
    }
}
