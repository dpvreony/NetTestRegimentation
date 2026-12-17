// Copyright (c) 2019 dpvreony and Contributors. All rights reserved.
// This file is licensed to you under the MIT license.
// See the LICENSE file in the project root for full license information.

using System;
using System.Collections.Generic;
using System.CommandLine;
using System.IO;
using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using NetTestRegimentation.XUnit.Logging;
using Xunit;

namespace NetTestRegimentation.IntegrationTests.SourceGenerator.DotNetTool
{
    /// <summary>
    /// Integration tests for <see cref="NetTestRegimentation.SourceGenerator.DotNetTool.Program"/>.
    /// </summary>
    public static class ProgramTests
    {
        /// <summary>
        /// Integration test for <see cref="NetTestRegimentation.SourceGenerator.DotNetTool.Program.RunJob(string[], IFileSystem, System.Func{ParserConfiguration}?, System.Func{InvocationConfiguration})"/> method.
        /// </summary>
        public sealed class RunJobMethod : TestWithLoggingBase
        {
            /// <summary>
            /// Initializes a new instance of the <see cref="RunJobMethod"/> class.
            /// </summary>
            /// <param name="output">XUnit Test Output Helper.</param>
            public RunJobMethod(ITestOutputHelper output)
                : base(output)
            {
            }

            /// <summary>
            /// Test that a successful run of the source generator tool generates code and returns zero.
            /// </summary>
            /// <returns>A <see cref="Task"/> representing the asynchronous operation.</returns>
            [Fact]
            public async Task GeneratesCodeAndReturnsZeroAsync()
            {
                await using (var outputWriter = new StringWriter())
                await using (var errorWriter = new StringWriter())
                {
                    Console.SetOut(outputWriter);
                    Console.SetError(errorWriter);

                    var projectFilePath = Path.GetFullPath("../../../../NetTestRegimentation.UnitTests/NetTestRegimentation.UnitTests.csproj");

                    var args = new[]
                    {
                        "--project-path",
                        projectFilePath,
                        "--whatif"
                    };

                    // we add a fake file, because the source generator tool checks for the existence of the project file before proceeding
                    // but actual file loading is done on physical file system, so we don't need to add any content to the fake file
                    // however writing is done to the fake file system to ensure we can check the output of the source generator tool without impacting the real world.
                    var files = new Dictionary<string, MockFileData>
                    {
                        {
                            projectFilePath,
                            new MockFileData(
                                string.Empty,
                                Encoding.UTF8)
                        }
                    };

                    var fileSystem = new MockFileSystem(files, Environment.CurrentDirectory);

                    var result = await NetTestRegimentation.SourceGenerator.DotNetTool.Program.RunJob(
                        args,
                        fileSystem,
                        null,
                        () => XUnitTestHelpers.CreateTestConsoleIntegration(
                            outputWriter,
                            errorWriter));

#pragma warning disable CA1848
#pragma warning disable CA1873 // Avoid potentially expensive logging
                    Logger.LogInformation("Console output: {ConsoleOutput}", outputWriter.ToString());
                    Logger.LogInformation("Console error: {ConsoleError}", errorWriter.ToString());
#pragma warning restore CA1873 // Avoid potentially expensive logging
#pragma warning restore CA1848

                    Assert.Equal(0, result);
                }
            }
        }
    }
}
