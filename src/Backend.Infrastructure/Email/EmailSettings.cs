using System.Runtime.CompilerServices;

namespace Backend.Infrastructure.Email
{
    public class EmailSettings
    {
        public string FromName { get; set; } = "Smart Charging App";
        public string FromEmail { get; set; } = "";
        public string SmtpHost { get; set; } = "";
        public int SmtpPort { get; set; } = 587;
        public bool UseStartTls { get; set; } = true;
        public string Username { get; set; } = "";
        public string Password { get; set; } = "";

    }
}