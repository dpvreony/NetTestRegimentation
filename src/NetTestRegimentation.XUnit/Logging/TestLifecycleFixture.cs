// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System.Threading.Tasks;
using Xunit;
using Xunit.v3;

namespace NetTestRegimentation.XUnit.Logging
{
    /// <summary>
    /// xUnit 4 lifecycle observer for test classes that implement <see cref="ITrackTestExecution"/>.
    /// Register this fixture at assembly level with <see cref="AssemblyFixtureAttribute"/>.
    /// </summary>
    public sealed class TestLifecycleFixture : INotifyTestLifecycleAsync
    {
        /// <inheritdoc/>
        public ValueTask OnTestStartingAsync(IXunitTest test)
        {
            if (TestContext.Current.TestClassInstance is ITrackTestExecution execution)
            {
                execution.OnTestStarting();
            }

            return default;
        }

        /// <inheritdoc/>
        public ValueTask OnTestFinishedAsync(IXunitTest test)
        {
            if (TestContext.Current.TestClassInstance is ITrackTestExecution execution)
            {
                var status = TestContext.Current.TestState?.Result switch
                {
                    TestResult.Passed => TestExecutionStatus.Passed,
                    TestResult.Failed => TestExecutionStatus.Failed,
                    TestResult.Skipped => TestExecutionStatus.Skipped,
                    TestResult.NotRun => TestExecutionStatus.NotRun,
                    _ => TestExecutionStatus.NotRun
                };

                execution.OnTestFinished(status);
            }

            return default;
        }
    }
}
