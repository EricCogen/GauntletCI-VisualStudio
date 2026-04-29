using System.ComponentModel;
using Microsoft.VisualStudio.Shell;

namespace GauntletCI.VisualStudio
{
    public class GauntletCIOptionsPage : DialogPage
    {
        [Category("GauntletCI")]
        [DisplayName("Executable")]
        [Description("Path to the gauntletci executable. Must be on PATH if left as default.")]
        public string Executable { get; set; } = "gauntletci";

        [Category("GauntletCI")]
        [DisplayName("Sensitivity")]
        [Description("Risk sensitivity filter: strict, balanced, or permissive.")]
        public string Sensitivity { get; set; } = "balanced";

        [Category("GauntletCI")]
        [DisplayName("Disable LLM")]
        [Description("Disable LLM enrichment. Recommended for fast local analysis.")]
        public bool NoLlm { get; set; } = true;
    }
}
