namespace Services.Services
{
    public static class PasswordPolicy
    {
        public const int MinLength = 8;

        public static string? Validate(string? password) =>
            string.IsNullOrWhiteSpace(password) || password.Length < MinLength
                ? $"Password must be at least {MinLength} characters."
                : null;
    }
}
