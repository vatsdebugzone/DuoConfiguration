using System.ComponentModel.DataAnnotations;

namespace DuoConfigurationApi.Models
{
    public class User
    {
        [Key]
        public int Id { get; set; }
        public string UserName { get; set; } = string.Empty;
        public string PasswordHash { get; set; } = string.Empty;
        public bool Is2FAEnabled { get; set; }
        public string? MfaKey { get; set; }
    }
}
