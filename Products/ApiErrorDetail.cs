namespace Products;

internal static class ApiErrorDetail
{
    public static string Format(Exception ex, IWebHostEnvironment env) =>
        env.IsDevelopment()
            ? ex.ToString()
            : $"{ex.GetType().Name}: {(string.IsNullOrWhiteSpace(ex.Message) ? "(no message)" : ex.Message)}";
}
