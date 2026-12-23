namespace CityWatch.Web.Helpers
{
    /// <summary>Session keys shared by the guard roster popup's handlers (RoosterHub > ROSTERS).</summary>
    public static class GuardRosterSession
    {
        /// <summary>
        /// Guard verified by Security License No + HR PIN in RoosterHub's "Roster Access Authentication".
        /// The roster's "All Sites" view lists only this guard's shifts.
        /// </summary>
        public const string VerifiedGuardIdKey = "GuardRosterVerifiedGuardId";
    }
}
