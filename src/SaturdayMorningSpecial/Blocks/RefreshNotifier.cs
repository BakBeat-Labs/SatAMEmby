using System;

namespace SaturdayMorningSpecial.Blocks
{
    /// <summary>
    /// Lets the refresh task tell the channel (instantiated separately by the server)
    /// that lineups changed, so Emby re-reads the channel content.
    /// </summary>
    public static class RefreshNotifier
    {
        public static event EventHandler LineupsChanged;

        public static void NotifyLineupsChanged()
        {
            LineupsChanged?.Invoke(null, EventArgs.Empty);
        }
    }
}
