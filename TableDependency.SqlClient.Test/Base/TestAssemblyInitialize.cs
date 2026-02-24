using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace TableDependency.SqlClient.Test.Base
{
    [TestClass]
    public class TestAssemblyInitialize
    {
        [AssemblyInitialize]
        public static void Initialize(TestContext context)
        {
            DockerSqlServerManager.EnsureStarted();
        }

        [AssemblyCleanup]
        public static void Cleanup()
        {
            // Optionally stop the container after all tests.
            // Comment out to keep the container running between test runs for faster iteration.
            // DockerSqlServerManager.Stop();
        }
    }
}
