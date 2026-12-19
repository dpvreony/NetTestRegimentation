// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace NetTestRegimentation.XUnit.Logging
{
    /// <summary>
    /// Represents the lifecycle of an individual test execution.
    /// </summary>
    public interface ITrackTestExecution
    {
        /// <summary>
        /// Gets the current test execution status.
        /// </summary>
        TestExecutionStatus Status { get; }

        /// <summary>
        /// Called when the test starts.
        /// </summary>
        void OnTestStarting();

        /// <summary>
        /// Called when the test finishes.
        /// </summary>
        /// <param name="status">The final test execution status.</param>
        void OnTestFinished(TestExecutionStatus status);
    }
}
