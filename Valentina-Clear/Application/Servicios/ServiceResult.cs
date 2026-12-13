namespace Valentina_Clear.Application.Servicios
{
    public class ServiceResult
    {
        public bool Ok { get; init; }
        public string? Error { get; init; }

        public static ServiceResult Success() => new() { Ok = true };
        public static ServiceResult Fail(string error) => new() { Ok = false, Error = error };
    }
}
