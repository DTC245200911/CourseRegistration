namespace Registration.Api.Clients;

public sealed class CourseCatalogGrpcOptions
{
    public string Address { get; set; } = string.Empty;

    public int DeadlineSeconds { get; set; } = 3;
}
