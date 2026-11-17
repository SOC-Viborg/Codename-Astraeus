namespace Astraeus.Blazor.Configuration
{
    [Obsolete("This class is deprecated. Use the new configuration system instead.")]
    public class OidcConfig
    {
        public string Authority { get; set; }
        public string ClientId { get; set; }
        public string ClientSecret { get; set; }
    }
}
