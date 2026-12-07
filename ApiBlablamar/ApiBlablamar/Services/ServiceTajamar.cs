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

            if (!response.IsSuccessStatusCode) return null;
            return await response.Content.ReadFromJsonAsync<PerfilTajamarDto>();
        }
        catch (HttpRequestException)
        {
            // La API del profe no responde: se trata como usuario no autenticado
            return null;
        }
    }
}