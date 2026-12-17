// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.CommandLine;
using System.IO.Abstractions;
using System.Threading.Tasks;
using NetTestRegimentation.SourceGenerator.DotNetTool.CommandLine;
using NetTestRegimentation.SourceGenerator.DotNetTool.Logging;
using Whipstaff.CommandLine.Hosting;

namespace NetTestRegimentation.SourceGenerator.DotNetTool
{
    /// <summary>
    /// Hosts the program entry point.
    /// </summary>
    public static class Program
    {
        /// <summary>
        /// Program entry point.
        /// </summary>
        /// <param name="args">Command line arguments.</param>
        /// <returns>0 for success, non 0 for failure.</returns>
        public static Task<int> Main(string[] args)
        {
            return RunJob(
                args,
                new FileSystem(),
                null,
                null);
        }

        /// <summary>
        /// Run wrapper, that allows for passing in custom parser and invocation configurations for testing.
        /// </summary>
        /// <param name="args">Command line arguments.</param>
        /// <param name="fileSystem">The file system abstraction.</param>
        /// <param name="parserConfigurationFunc">Function for passing in a parser configuration to override the default behaviour of the command line parser.</param>
        /// <param name="invocationConfigurationFunc">Function for passing in a configuration to override the default invocation behaviour of the command line runner. Useful for testing and redirecting the console.</param>
        /// <returns>A <see cref="Task{TResult}"/> representing the result of the asynchronous operation.</returns>
        public static Task<int> RunJob(
            string[] args,
            IFileSystem fileSystem,
            Func<ParserConfiguration>? parserConfigurationFunc,
            Func<InvocationConfiguration>? invocationConfigurationFunc)
        {
            return HostRunner.RunSimpleCliJobAsync<
                SourceGeneratorCommandLineJob,
                SourceGeneratorCommandLineArgModel,
                SourceGeneratorCommandLineArgModelBinder,
                SourceGeneratorCommandLineHandlerFactory>(
                args,
                static (fs, logger) => new SourceGeneratorCommandLineJob(
                    new SourceGeneratorCommandLineJobLogMessageActionsWrapper(
                        new SourceGeneratorCommandLineJobLogMessageActions(),
                        logger),
                    fs),
                fileSystem,
                parserConfigurationFunc,
                invocationConfigurationFunc);
        }
    }
}
