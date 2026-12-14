using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Valentina_Clear.Tests.Infra
{
    /// <summary>
    /// Cliente HTTP con cookies que se comporta como el navegador de una persona:
    /// entra por el formulario de login real (con token antiforgery).
    /// </summary>
    public class Navegador
    {
        public HttpClient Http { get; }

        private Navegador(HttpClient http) => Http = http;

        public static Navegador Nuevo(AppFixture app)
            => new(app.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false }));

        /// <summary>Intenta ingresar. Devuelve true si el login redirigió (ingreso correcto).</summary>
        public async Task<bool> IngresarAsync(string usuario, string password)
        {
            var token = await TokenDeAsync("/Account/Login");

            var res = await Http.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["UserNameOrEmail"] = usuario,
                ["Password"] = password,
                ["__RequestVerificationToken"] = token
            }));

            return res.StatusCode == HttpStatusCode.Redirect;
        }

        public Task<HttpResponseMessage> GetAsync(string url) => Http.GetAsync(url);

        public async Task<string> HtmlAsync(string url)
        {
            var res = await Http.GetAsync(url);
            var body = await res.Content.ReadAsStringAsync();

            if (!res.IsSuccessStatusCode)
                throw new HttpRequestException(
                    $"GET {url} devolvió {(int)res.StatusCode} (Location: {res.Headers.Location}). Cuerpo: {body[..Math.Min(body.Length, 400)]}");

            return body;
        }

        /// <summary>Lee el token antiforgery del primer formulario de la página.</summary>
        public async Task<string> TokenDeAsync(string url)
        {
            var html = await HtmlAsync(url);
            var m = Regex.Match(html, "name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"");
            if (!m.Success) throw new InvalidOperationException($"No se encontró el token antiforgery en {url}");
            return m.Groups[1].Value;
        }
    }
}
