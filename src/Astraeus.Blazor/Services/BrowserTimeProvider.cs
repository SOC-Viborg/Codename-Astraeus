namespace Astraeus.Blazor.Services
{
    public sealed class BrowserTimeProvider : TimeProvider
    {
        private TimeZoneInfo? browserLocalTimeZone;
        public bool IsLocalTimeZoneSet => browserLocalTimeZone != null;

        public override TimeZoneInfo LocalTimeZone
            => browserLocalTimeZone ?? base.LocalTimeZone;

        public void SetBrowserTimeZone(string timeZoneId)
        {
            if (!TimeZoneInfo.TryFindSystemTimeZoneById(timeZoneId, out var timeZone))
            {
                timeZone = TimeZoneInfo.Utc;
            }

            if (timeZone != browserLocalTimeZone)
            {
                browserLocalTimeZone = timeZone;
            }
        }
    }

}
