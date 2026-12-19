// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using NetTestRegimentation.XUnit.Logging;
using Xunit;

namespace NetTestRegimentation.UnitTests
{
    /// <summary>
    /// Tests for ContinuousIntegration argument matching.
    /// </summary>
    public sealed class ContinuousIntegrationConfigurationTest
    {
        /// <summary>
        /// Verifies exact case-insensitive argument matching.
        /// </summary>
        /// <param name="argument">The argument to test.</param>
        [Theory]
        [InlineData("ContinuousIntegration")]
        [InlineData("continuousintegration")]
        [InlineData("--ContinuousIntegration")]
        [InlineData("-CONTINUOUSINTEGRATION")]
        public void ExactArgumentsActivateContinuousIntegration(string argument)
        {
            Assert.True(ContinuousIntegrationConfiguration.IsContinuousIntegrationArgument(argument));
            Assert.True(ContinuousIntegrationConfiguration.ContainsContinuousIntegrationArgument(new[] { argument }));
        }

        /// <summary>
        /// Verifies unrelated arguments do not activate buffering.
        /// </summary>
        /// <param name="argument">The argument to test.</param>
        [Theory]
        [InlineData("NotContinuousIntegration")]
        [InlineData("ContinuousIntegrationExtra")]
        [InlineData("continuous integration")]
        [InlineData("test.method.name")]
        public void SimilarArgumentsDoNotActivateContinuousIntegration(string argument)
        {
            Assert.False(ContinuousIntegrationConfiguration.IsContinuousIntegrationArgument(argument));
        }
    }
}
