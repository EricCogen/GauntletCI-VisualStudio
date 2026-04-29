using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Newtonsoft.Json;

namespace GauntletCI.VisualStudio.Services
{
    internal class Finding
    {
        public string RuleId { get; set; } = "";
        public string RuleName { get; set; } = "";
        public string Summary { get; set; } = "";
        public string Evidence { get; set; } = "";
        public string WhyItMatters { get; set; } = "";
        public string SuggestedAction { get; set; } = "";
        public int Severity { get; set; }
        public string? FilePath { get; set; }
        public int? Line { get; set; }
    }

    internal class AnalyzeResult
    {
        public string? CommitSha { get; set; }
        public bool HasFindings { get; set; }
        public List<Finding> Findings { get; set; } = new();
        public int RulesEvaluated { get; set; }
    }

    internal static class GauntletCIRunner
    {
        // severity: 0=Info, 1=Advisory, 2=Warn, 3=Block
        internal const int SeverityBlock = 3;
        internal const int SeverityWarn = 2;

        internal static (AnalyzeResult? result, string? error) Run(
            string workingDirectory,
            string executable,
            string sensitivity,
            bool noLlm)
        {
            var args = $"analyze --output json --no-banner --sensitivity {sensitivity}";
            if (noLlm) args += " --no-llm";

            var psi = new ProcessStartInfo
            {
                FileName = executable,
                Arguments = args,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };

            string stdout;
            int exitCode;

            try
            {
                using var process = Process.Start(psi)!;
                stdout = process.StandardOutput.ReadToEnd();
                process.WaitForExit();
                exitCode = process.ExitCode;
            }
            catch (Exception ex)
            {
                return (null, $"Failed to start GauntletCI: {ex.Message}");
            }

            // exit 0 = no findings, exit 1 = findings present - both valid
            if (exitCode != 0 && exitCode != 1)
            {
                return (null, $"GauntletCI exited with code {exitCode}");
            }

            try
            {
                var result = JsonConvert.DeserializeObject<AnalyzeResult>(stdout);
                return (result, null);
            }
            catch (Exception ex)
            {
                return (null, $"Failed to parse GauntletCI output: {ex.Message}");
            }
        }
    }
}
