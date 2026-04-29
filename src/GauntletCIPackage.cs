using System;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.VisualStudio.Shell;
using Task = System.Threading.Tasks.Task;

namespace GauntletCI.VisualStudio
{
    [PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
    [Guid(GauntletCIPackage.PackageGuidString)]
    [ProvideMenuResource("Menus.ctmenu", 1)]
    [ProvideOptionPage(typeof(GauntletCIOptionsPage), "GauntletCI", "General", 0, 0, true)]
    [ProvideAutoLoad(Microsoft.VisualStudio.VSConstants.UICONTEXT.SolutionExists_string,
                     PackageAutoLoadFlags.BackgroundLoad)]
    public sealed class GauntletCIPackage : AsyncPackage
    {
        public const string PackageGuidString = "a4f8c2d1-3b7e-4f90-8a5d-c6e1234abcde";

        protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
        {
            await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            await AnalyzeCommand.InitializeAsync(this);
        }
    }
}
