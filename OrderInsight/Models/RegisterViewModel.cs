namespace OrderInsight.Models
{
    public class RegisterViewModel
    {
        public string Name { get; set; }
        public string Surname { get; set; }
        public string UserName { get; set; }
        public string Email { get; set; }
        public string Password { get; set; }
        public string ConfirmPassword { get; set; }

        // Yönetici yeni kullanıcı eklerken seçiyor (ilk kullanıcı her zaman Yönetici oluyor)
        public string? Role { get; set; }
    }
}
