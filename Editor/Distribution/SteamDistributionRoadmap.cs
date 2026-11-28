namespace FurkanGok.BuildFlow.Distribution
{
    /// <summary>
    /// Documents Steam distribution capabilities shipped with BuildFlow.
    /// </summary>
    public static class SteamDistributionRoadmap
    {
        public const string ProviderId = "steam.steampipe";
        public const string DisplayName = "Steam (SteamPipe)";

        public const string Summary =
            "Steam is a distribution destination for successful Windows Standalone builds. " +
            "It is not a Unity BuildTarget. BuildFlow stages content, writes multi-depot VDF scripts, " +
            "optionally uploads with SteamCMD, and can poll partner Web API status.";

        public static readonly string[] ImplementedCapabilities =
        {
            "Steam AppID configuration",
            "Multi-depot ID mapping",
            "Content staging from Windows build output",
            "VDF configuration generation",
            "Optional SteamCMD upload with explicit confirmation",
            "Branch / SetLive warning",
            "Optional Steam Web API status polling"
        };

        public static readonly string[] PlannedCapabilities =
        {
            "Per-depot content root mapping UI",
            "Steamworks build detail parsing",
            "Remote build-agent handoff for non-Windows depots"
        };
    }
}
