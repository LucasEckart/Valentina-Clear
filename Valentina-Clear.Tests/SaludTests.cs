using System.Net;
using Valentina_Clear.Tests.Infra;

namespace Valentina_Clear.Tests
{
    /// <summary>/salud: lo usa el healthcheck de docker-compose (paso 1 del cierre de fase).</summary>
    [Collection(AppCollection.Nombre)]
    public class SaludTests
    {
        private readonly AppFixture _app;

        public SaludTests(AppFixture app) => _app = app;

        [Fact]
        public async Task Salud_responde_sin_iniciar_sesion_y_con_la_base_conectada()
        {
            var http = _app.CreateClient(new() { AllowAutoRedirect = false });

            var resp = await http.GetAsync("/salud");

            Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
            Assert.Equal("Healthy", await resp.Content.ReadAsStringAsync());
        }
    }
}
