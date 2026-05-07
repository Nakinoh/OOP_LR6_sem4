using Forecast.Clients;
using Forecast.Models.Weather;
using Forecast.Shared.Responses;
using Forecast.Utils;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.VisualStudio.TestPlatform.TestHost;
using Moq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace Forecast.IntegrationTests
{
    [TestFixture]
    public class WeatherApiEndpointTests
    {
        private WebApplicationFactory<Program> _factory;
        private Mock<IWeatherDataClient> _mockClient;

        [SetUp]
        public void Setup()
        {
            _mockClient = new Mock<IWeatherDataClient>();

            _factory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder =>
                {
                    builder.ConfigureServices(services =>
                    {
                        // Удаляем оригинальную регистрацию IWeatherDataClient
                        var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IWeatherDataClient));
                        if (descriptor != null) services.Remove(descriptor);
                        // Добавляем mock
                        services.AddSingleton(_mockClient.Object);
                    });
                });
        }

        [TearDown]
        public void TearDown()
        {
            _factory.Dispose();
        } 

        [Test]
        public async Task GetWeather_ValidCoordinates_ReturnsOkWithSuccess()
        {
            // Arrange
            _mockClient
                .Setup(c => c.LocationCurrentTemperature(18.300231990440125m, -64.8251590359234m))
                .ReturnsAsync(23.5m);

            var client = _factory.CreateClient();

            // Act
            var response = await client.GetAsync("/api/v1/weather?lat=18.300231990440125&lon=-64.8251590359234");
            var content = await response.Content.ReadAsStringAsync();

            // Assert
            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
            var success = JsonSerializer.Deserialize<Success<CurrentWeather>>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            Assert.That(success, Is.Not.Null);
            Assert.That(success.Data.Temperature, Is.EqualTo(23.5m));
            Assert.That(success.Message, Is.EqualTo("success"));
        }

        [Test]
        [TestCase("abc", "-64.8251", "invalid coordinates")]
        [TestCase("18.3002", "xyz", "invalid coordinates")]
        [TestCase("", "", "invalid coordinates")]
        [TestCase("9999999999999999999999999999999999999999", "-64.8251", "invalid coordinates")] // Overflow
        public async Task GetWeather_InvalidCoordinates_ReturnsBadRequest(string lat, string lon, string expectedMessage)
        {
            var client = _factory.CreateClient();
            var response = await client.GetAsync($"/api/v1/weather?lat={lat}&lon={lon}");
            var content = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
            var status = JsonSerializer.Deserialize<Status>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            Assert.That(status, Is.Not.Null);
            Assert.That(status.Code, Is.EqualTo(400));
            Assert.That(status.Message, Is.EqualTo(expectedMessage));
        }

        [Test]
        public async Task GetWeather_WhenClientThrowsApiCallException_ReturnsInternalServerError()
        {
            _mockClient
                .Setup(c => c.LocationCurrentTemperature(It.IsAny<decimal>(), It.IsAny<decimal>()))
                .ThrowsAsync(new ApiCallException("openweather api error"));

            var client = _factory.CreateClient();
            var response = await client.GetAsync("/api/v1/weather?lat=10&lon=20");
            var content = await response.Content.ReadAsStringAsync();

            Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.InternalServerError));
            var status = JsonSerializer.Deserialize<Status>(content, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            Assert.That(status.Code, Is.EqualTo(500));
            Assert.That(status.Message, Does.Contain("openweather api error"));
        }
    }
}
