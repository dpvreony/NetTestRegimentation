# .Net Test Regimentation
Unit Test Regimentation for .NET provides a way to structure unit tests and enforce testing patterns via interfaces.

If you start by reading https://haacked.com/archive/2012/01/02/structuring-unit-tests.aspx/ to get an understanding of the structuring being used.
We then go beyond it to describe the different types of tests that can be carried out on a method.

## Source generator tool

Run `nettestregimentation-sourcegen --project-path <test-project.csproj>` to generate test code for public, non-abstract classes in the test project's direct and transitive project references. Package references are not selected. The projects and their references must be loadable by MSBuild; check workspace warnings and errors if expected code is missing.

Add `--whatif` to report what would be generated without writing files.
