using System;
using System.Data.SqlClient;
using System.Diagnostics;
using System.IO;
using System.Threading;

namespace TableDependency.SqlClient.Test.Base
{
    /// <summary>
    /// Manages a SQL Server Docker container for integration tests.
    /// Starts the container via docker-compose and initializes the database.
    /// </summary>
    public static class DockerSqlServerManager
    {
        private const string SaPassword = "Strong!Passw0rd123";
        private const string ContainerName = "sqltabledependency-tests";
        private const int MaxWaitSeconds = 120;

        public static string SaConnectionString =>
            $"Data Source=localhost,1433;Initial Catalog=TableDependencyDB;User ID=sa;Password={SaPassword}";

        public static string TestUserConnectionString =>
            $"Data Source=localhost,1433;Initial Catalog=TableDependencyDB;User ID=Test_User;Password={SaPassword}";

        /// <summary>
        /// Ensures the Docker SQL Server container is running and the database is initialized.
        /// </summary>
        public static void EnsureStarted()
        {
            var solutionDir = FindSolutionDirectory();
            if (solutionDir == null)
                throw new InvalidOperationException("Could not find solution directory containing docker-compose.yml.");

            StartContainer(solutionDir);
            WaitForSqlServer();
            InitializeDatabase(solutionDir);
        }

        /// <summary>
        /// Stops and removes the Docker container.
        /// </summary>
        public static void Stop()
        {
            var solutionDir = FindSolutionDirectory();
            if (solutionDir != null)
            {
                RunProcess("docker-compose", "down", solutionDir);
            }
        }

        private static void StartContainer(string workingDir)
        {
            // Check if container is already running
            var result = RunProcess("docker", $"inspect -f \"{{{{.State.Running}}}}\" {ContainerName}", workingDir, throwOnError: false);
            if (result.Trim().Contains("true"))
            {
                Console.WriteLine($"[Docker] Container '{ContainerName}' is already running.");
                return;
            }

            Console.WriteLine("[Docker] Starting SQL Server container...");
            RunProcess("docker-compose", "up -d", workingDir);
        }

        private static void WaitForSqlServer()
        {
            Console.WriteLine("[Docker] Waiting for SQL Server to be ready...");

            var masterConnectionString = $"Data Source=localhost,1433;Initial Catalog=master;User ID=sa;Password={SaPassword};Connect Timeout=5";
            var stopwatch = Stopwatch.StartNew();

            while (stopwatch.Elapsed.TotalSeconds < MaxWaitSeconds)
            {
                try
                {
                    using (var connection = new SqlConnection(masterConnectionString))
                    {
                        connection.Open();
                        using (var cmd = connection.CreateCommand())
                        {
                            cmd.CommandText = "SELECT 1";
                            cmd.ExecuteScalar();
                        }
                    }

                    Console.WriteLine($"[Docker] SQL Server is ready (took {stopwatch.Elapsed.TotalSeconds:F1}s).");
                    return;
                }
                catch
                {
                    Thread.Sleep(2000);
                }
            }

            throw new TimeoutException($"SQL Server did not become ready within {MaxWaitSeconds} seconds.");
        }

        private static void InitializeDatabase(string solutionDir)
        {
            Console.WriteLine("[Docker] Initializing database...");

            var scriptPath = Path.Combine(solutionDir, "TableDependency.SqlClient.Test", "Scripts", "DockerInit.sql");
            if (!File.Exists(scriptPath))
                throw new FileNotFoundException("Database initialization script not found.", scriptPath);

            var script = File.ReadAllText(scriptPath);
            var masterConnectionString = $"Data Source=localhost,1433;Initial Catalog=master;User ID=sa;Password={SaPassword};Connect Timeout=30";

            // Split on GO statements and execute each batch
            var batches = System.Text.RegularExpressions.Regex.Split(script, @"^\s*GO\s*$",
                System.Text.RegularExpressions.RegexOptions.Multiline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);

            using (var connection = new SqlConnection(masterConnectionString))
            {
                connection.Open();
                foreach (var batch in batches)
                {
                    var trimmed = batch.Trim();
                    if (string.IsNullOrEmpty(trimmed)) continue;

                    using (var cmd = connection.CreateCommand())
                    {
                        cmd.CommandText = trimmed;
                        cmd.ExecuteNonQuery();
                    }
                }
            }

            Console.WriteLine("[Docker] Database initialized successfully.");
        }

        private static string FindSolutionDirectory()
        {
            var dir = AppDomain.CurrentDomain.BaseDirectory;
            while (dir != null)
            {
                if (File.Exists(Path.Combine(dir, "docker-compose.yml")))
                    return dir;
                dir = Directory.GetParent(dir)?.FullName;
            }
            return null;
        }

        private static string RunProcess(string fileName, string arguments, string workingDir, bool throwOnError = true)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using (var process = Process.Start(psi))
            {
                var output = process.StandardOutput.ReadToEnd();
                var error = process.StandardError.ReadToEnd();
                process.WaitForExit();

                if (throwOnError && process.ExitCode != 0)
                    throw new InvalidOperationException($"Process '{fileName} {arguments}' failed (exit code {process.ExitCode}): {error}");

                return output;
            }
        }
    }
}
