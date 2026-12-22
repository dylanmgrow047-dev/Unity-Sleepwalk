namespace Sleepwalk.Core
{
    /// <summary>
    /// A few facts that must survive a scene change (the apartment and the dream are separate scenes).
    /// </summary>
    public static class GameSession
    {
        /// <summary>
        /// Set when you wake up from a dream, so the apartment scene skips the title screen and puts you straight
        /// back in the apartment. The GameManager reads and clears it.
        /// </summary>
        public static bool SkipTitleOnce;
    }
}
