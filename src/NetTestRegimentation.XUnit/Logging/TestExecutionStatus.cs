// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

namespace NetTestRegimentation.XUnit.Logging
{
    /// <summary>
    /// Represents the lifecycle status of a test execution.
    /// </summary>
    public enum TestExecutionStatus
    {
        /// <summary>
        /// The test has not started.
        /// </summary>
        NotStarted,

        /// <summary>
        /// The test is running.
        /// </summary>
        Running,

        /// <summary>
        /// The test passed.
        /// </summary>
        Passed,

        /// <summary>
        /// The test failed.
        /// </summary>
        Failed,

        /// <summary>
        /// The test was skipped.
        /// </summary>
        Skipped,

        /// <summary>
        /// The test was not run.
        /// </summary>
        NotRun
    }
}
