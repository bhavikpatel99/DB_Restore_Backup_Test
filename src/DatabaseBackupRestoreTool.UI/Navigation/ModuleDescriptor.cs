using System.Collections.Generic;

namespace DatabaseBackupRestoreTool.UI.Navigation
{
    /// <summary>Static description of a module: sidebar text, page header, icon and delivery plan.</summary>
    public sealed class ModuleDescriptor
    {
        public ModuleDescriptor(
            AppModule module,
            string group,
            string title,
            string subtitle,
            string iconGlyph,
            int implementedInPhase,
            string plannedPhaseText,
            string formName,
            IReadOnlyList<string> plannedFeatures)
        {
            Module = module;
            Group = group;
            Title = title;
            Subtitle = subtitle;
            IconGlyph = iconGlyph;
            ImplementedInPhase = implementedInPhase;
            PlannedPhaseText = plannedPhaseText;
            FormName = formName;
            PlannedFeatures = plannedFeatures;
        }

        public AppModule Module { get; }

        /// <summary>Sidebar section heading.</summary>
        public string Group { get; }

        public string Title { get; }

        /// <summary>One-line description shown under the page title.</summary>
        public string Subtitle { get; }

        public string IconGlyph { get; }

        /// <summary>Development phase in which the module's real screen is delivered.</summary>
        public int ImplementedInPhase { get; }

        public string PlannedPhaseText { get; }

        /// <summary>Name of the form that implements the module.</summary>
        public string FormName { get; }

        public IReadOnlyList<string> PlannedFeatures { get; }
    }
}
