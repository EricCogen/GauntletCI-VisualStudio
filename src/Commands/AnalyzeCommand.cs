using System;
using System.ComponentModel.Design;
using System.IO;
using System.Linq;
using EnvDTE;
using GauntletCI.VisualStudio.Services;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

namespace GauntletCI.VisualStudio.Commands
{
    internal sealed class AnalyzeCommand
    {
        // Command IDs must match the .vsct file
        public const int CommandId = 0x0100;
        public static readonly Guid CommandSet = new Guid("a4f8c2d1-3b7e-4f90-8a5d-c6e1234abcdf");

        private readonly AsyncPackage _package;

        private AnalyzeCommand(AsyncPackage package, OleMenuCommandService commandService)
        {
            _package = package;
            var menuCommandId = new CommandID(CommandSet, CommandId);
            var menuItem = new OleMenuCommand(Execute, menuCommandId);
            commandService.AddCommand(menuItem);
        }

        public static async Task InitializeAsync(AsyncPackage package)
        {
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(package.DisposalToken);
            var commandService = await package.GetServiceAsync(typeof(IMenuCommandService)) as OleMenuCommandService;
            _ = new AnalyzeCommand(package, commandService!);
        }

        private void Execute(object sender, EventArgs e)
        {
            ThreadHelper.ThrowIfNotOnUIThread();

            var dte = (DTE)((IServiceProvider)_package).GetService(typeof(DTE));
            var solutionPath = dte?.Solution?.FullName;
            if (string.IsNullOrEmpty(solutionPath))
            {
                ShowError("No solution is open. Open a .NET solution before running GauntletCI.");
                return;
            }

            var workDir = Path.GetDirectoryName(solutionPath)!;
            var options = (GauntletCIOptionsPage)_package.GetDialogPage(typeof(GauntletCIOptionsPage));

            var pane = GetOrCreateOutputPane("GauntletCI");
            pane.Clear();
            pane.OutputString($"GauntletCI: analyzing {workDir}\n");

            var (result, error) = GauntletCIRunner.Run(
                workDir,
                options.Executable,
                options.Sensitivity,
                options.NoLlm);

            if (error != null)
            {
                pane.OutputString($"ERROR: {error}\n");
                ShowError(error);
                return;
            }

            if (result == null || !result.HasFindings)
            {
                pane.OutputString($"No findings. {result?.RulesEvaluated ?? 0} rules evaluated.\n");
                return;
            }

            foreach (var finding in result.Findings)
            {
                var sev = finding.Severity >= 3 ? "Block" :
                          finding.Severity == 2 ? "Warn" :
                          finding.Severity == 1 ? "Advisory" : "Info";
                var loc = finding.FilePath != null ? $" [{finding.FilePath}:{finding.Line}]" : "";
                pane.OutputString($"[{sev}] {finding.RuleId}: {finding.Summary}{loc}\n");
            }

            var blockCount = result.Findings.Count(f => f.Severity >= GauntletCIRunner.SeverityBlock);
            pane.OutputString($"\n{result.Findings.Count} finding(s), {blockCount} blocking. {result.RulesEvaluated} rules evaluated.\n");
            pane.Activate();
        }

        private IVsOutputWindowPane GetOrCreateOutputPane(string paneName)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            var outputWindow = (IVsOutputWindow)((IServiceProvider)_package).GetService(typeof(SVsOutputWindow));
            var paneGuid = new Guid("C6B5C6B1-C7A7-4C2E-B5C2-4C3D8A9BFAE1");
            outputWindow.CreatePane(ref paneGuid, paneName, 1, 1);
            outputWindow.GetPane(ref paneGuid, out var pane);
            return pane;
        }

        private static void ShowError(string message)
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            Microsoft.VisualStudio.Shell.VsShellUtilities.ShowMessageBox(
                ServiceProvider.GlobalProvider,
                message,
                "GauntletCI",
                OLEMSGICON.OLEMSGICON_WARNING,
                OLEMSGBUTTON.OLEMSGBUTTON_OK,
                OLEMSGDEFBUTTON.OLEMSGDEFBUTTON_FIRST);
        }
    }
}
