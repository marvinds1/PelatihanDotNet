namespace Services.Dtos
{
    public class LoginResponse
    {
        public bool Success { get; set; }
        public string Error { get; set; } = string.Empty;
    }
}
