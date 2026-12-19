// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;

namespace NetTestRegimentation.XUnit.Logging
{
    /// <summary>
    /// Detects the ContinuousIntegration runner argument.
    /// </summary>
    public static class ContinuousIntegrationConfiguration
    {
        /// <summary>
        /// The runner argument name.
        /// </summary>
        public const string ArgumentName = "ContinuousIntegration";

        /// <summary>
        /// Gets a value indicating whether ContinuousIntegration was detected in the runner arguments.
        /// </summary>
        public static bool IsEnabled => ContainsContinuousIntegrationArgument(Environment.GetCommandLineArgs());

        /// <summary>
        /// Checks whether an argument is exactly the ContinuousIntegration flag.
        /// </summary>
        /// <param name="argument">The argument to check.</param>
        /// <returns>True when the argument exactly matches the flag.</returns>
        public static bool IsContinuousIntegrationArgument(string? argument)
        {
            if (argument == null)
            {
                return false;
            }

            return string.Equals(argument, ArgumentName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(argument, "--" + ArgumentName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(argument, "-" + ArgumentName, StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Checks argument tokens for the exact ContinuousIntegration flag.
        /// </summary>
        /// <param name="arguments">The runner arguments.</param>
        /// <returns>True when the flag is present.</returns>
        public static bool ContainsContinuousIntegrationArgument(IEnumerable<string>? arguments)
        {
            if (arguments == null)
            {
                return false;
            }

            foreach (var argument in arguments)
            {
                if (IsContinuousIntegrationArgument(argument))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
