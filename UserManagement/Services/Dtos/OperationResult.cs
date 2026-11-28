namespace Services.Dtos
{
    public record OperationResult(bool Success, string Error = "")
    {
        public static OperationResult Ok() => new(true);
        public static OperationResult Fail(string error) => new(false, error);
    }
}
