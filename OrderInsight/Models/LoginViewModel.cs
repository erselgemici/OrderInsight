namespace OrderInsight.Models
{
    public class LoginViewModel
    {
        // Kullanıcı adı ya da e-posta adresi yazılabilir
        public string UserName { get; set; }
        public string Password { get; set; }
        public bool RememberMe { get; set; }
        public string? ReturnUrl { get; set; }
    }
}
