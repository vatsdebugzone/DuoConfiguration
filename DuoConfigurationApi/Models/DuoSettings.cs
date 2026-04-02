namespace DuoConfigurationApi.Models
{
    public class DuoSettings
    {
        public string ClientId { get; set; } = string.Empty;
        public string ClientSecret { get; set; } = string.Empty;
        public string ApiHost { get; set; } = string.Empty;
        public string RedirectUri { get; set; } = string.Empty;
    }
}
