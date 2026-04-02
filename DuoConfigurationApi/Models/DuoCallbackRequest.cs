namespace DuoConfigurationApi.Models
{
    public class DuoCallbackRequest
    {
        public string State { get; set; } = string.Empty;
        public string DuoCode { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
    }
}
