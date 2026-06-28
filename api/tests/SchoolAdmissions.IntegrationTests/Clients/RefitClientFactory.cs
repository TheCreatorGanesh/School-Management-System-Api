using Refit;

namespace SchoolAdmissions.IntegrationTests.Clients;

internal static class RefitClientFactory
{
    private static readonly RefitSettings Settings = new()
    {
        ContentSerializer = new SystemTextJsonContentSerializer()
    };

    public static T Create<T>(HttpClient httpClient) =>
        RestService.For<T>(httpClient, Settings);

    public static HttpClient CreateUnauthenticatedHttpClient(Uri baseAddress, TimeSpan timeout) =>
        new(new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (message, cert, chain, errors) =>
            {
                if (message.RequestUri?.Host is "localhost" or "127.0.0.1")
                    return true;
                return errors == System.Net.Security.SslPolicyErrors.None;
            }
        })
        {
            BaseAddress = baseAddress,
            Timeout = timeout
        };
}
