using ApiBlablamar.DTOs;

namespace ApiBlablamar.Services;

public class ServiceTajamar
{
    private readonly HttpClient _client;

    public ServiceTajamar(HttpClient client)
    {
        _client = client;
    }

    public async Task<PerfilTajamarDto?> GetPerfilAsync(string authorization)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "api/Usuarios/Perfil");
        request.Headers.TryAddWithoutValidation("Authorization", authorization);

        try
        {
            using var response = await _client.SendAsync(request);
            string cuerpo = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<PerfilTajamarDto>();
        }
        catch (HttpRequestException ex)
        {
            return null;
        }
    }
}