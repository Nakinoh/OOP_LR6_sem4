using Forecast.Clients;
using Forecast.Utils;
using Microsoft.Extensions.Configuration;
using RichardSzalay.MockHttp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace Forecast.IntegrationTests
{
    [TestFixture]
    public class OpenWeatherDataClientTests
    {
        [Test]
        public async Task LocationCurrentTemperature_ValidResponse_ReturnsTemp()
        {
            var mockHttp = new MockHttpMessageHandler();
            mockHttp.When("https://api.openweathermap.org/data/2.5/weather?lat=55&lon=82&appid=7ef6f4e49b94cfc03592ce2f30203978&units=metric")
                    .Respond("application/json", "{\"main\":{\"temp\":22.5}}");

            var httpClient = mockHttp.ToHttpClient();
            httpClient.BaseAddress = new Uri("https://api.openweathermap.org/data/2.5/weather");

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["OPENWEATHER_API_KEY"] = "7ef6f4e49b94cfc03592ce2f30203978",
                    ["OPENWEATHER_BASE_URL"] = "https://api.openweathermap.org/data/2.5/weather"
                })
                .Build();

            var client = new OpenWeatherDataClient(config, httpClient);
            var temp = await client.LocationCurrentTemperature(55m, 82m);

            Assert.That(temp, Is.EqualTo(22.5m));
        }

        [Test]
        public void Constructor_WhenBaseUrlMissing_Throws()
        {
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["OPENWEATHER_API_KEY"] = "key"
                    // OPENWEATHER_BASE_URL отсутствует
                })
                .Build();
            var httpClient = new HttpClient();

            Assert.Throws<UriFormatException>(() => new OpenWeatherDataClient(config, httpClient));
        }

        [Test]
        public void LocationCurrentTemperature_WhenApiKeyMissing_ThrowsApiCallException()
        {
            var mockHttp = new MockHttpMessageHandler();
            mockHttp.When("*").Respond(HttpStatusCode.Unauthorized); // 401

            var httpClient = mockHttp.ToHttpClient();
            httpClient.BaseAddress = new Uri("https://api.openweathermap.org/data/2.5/weather");

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["OPENWEATHER_BASE_URL"] = "https://api.openweathermap.org/data/2.5/weather"
                    // ключ отсутствует
                })
                .Build();

            var client = new OpenWeatherDataClient(config, httpClient);
            var ex = Assert.ThrowsAsync<ApiCallException>(async () =>
                await client.LocationCurrentTemperature(55m, 82m));
            Assert.That(ex.Message, Contains.Substring("401"));
        }

        [TestCase(HttpStatusCode.BadRequest, 400)]
        [TestCase(HttpStatusCode.Unauthorized, 401)]
        [TestCase(HttpStatusCode.NotFound, 404)]
        [TestCase(HttpStatusCode.InternalServerError, 500)]
        public async Task LocationCurrentTemperature_WhenHttpError_ThrowsApiCallExceptionWithStatusCode(HttpStatusCode statusCode, int expectedCode)
        {
            var mockHttp = new MockHttpMessageHandler();
            mockHttp.When("*").Respond(statusCode);

            var httpClient = mockHttp.ToHttpClient();
            httpClient.BaseAddress = new Uri("https://api.openweathermap.org/data/2.5/weather");

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["OPENWEATHER_API_KEY"] = "test",
                    ["OPENWEATHER_BASE_URL"] = "https://api.openweathermap.org/data/2.5/weather"
                })
                .Build();

            var client = new OpenWeatherDataClient(config, httpClient);
            var ex = Assert.ThrowsAsync<ApiCallException>(async () =>
                await client.LocationCurrentTemperature(55m, 82m));
            Assert.That(ex.Message, Does.Contain(expectedCode.ToString()));
        }

        [Test]
        public void LocationCurrentTemperature_WhenNetworkError_ThrowsApiCallExceptionWithInnerException()
        {
            var mockHttp = new MockHttpMessageHandler();
            mockHttp.When("*").Throw(new HttpRequestException("Network failure"));

            var httpClient = mockHttp.ToHttpClient();
            httpClient.BaseAddress = new Uri("https://api.openweathermap.org/data/2.5/weather");

            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["OPENWEATHER_API_KEY"] = "test",
                    ["OPENWEATHER_BASE_URL"] = "https://api.openweathermap.org/data/2.5/weather"
                })
                .Build();

            var client = new OpenWeatherDataClient(config, httpClient);
            var ex = Assert.ThrowsAsync<ApiCallException>(async () =>
                await client.LocationCurrentTemperature(55m, 82m));
            Assert.That(ex.Message, Does.StartWith("failed to call openweather:"));
            Assert.That(ex.InnerException, Is.TypeOf<HttpRequestException>());
        }
    }
}
