using Forecast.Api;
using Forecast.Clients;
using Forecast.Controllers;
using Forecast.Models.Weather;
using Forecast.Utils;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Moq;
using RichardSzalay.MockHttp;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using static System.Net.WebRequestMethods;
using NUnit.Framework;

namespace Forecast.IntegrationTests
{
    [TestFixture]
    public class CurrentWeatherControllerTests
    {
        [Test]
        public async Task GetCurrentWeather_ValidCoordinates_ReturnsTempreture()
        {
            decimal expectedTemp = 22.5m;
            decimal lat = 50.0m;
            decimal lng = 82.0m;
            var mockClient = new Mock<IWeatherDataClient>();
            mockClient.Setup(_ => _.LocationCurrentTemperature(lat, lng))
                .ReturnsAsync(expectedTemp);

            var controller = new CurrentWeatherController(mockClient.Object);

            CurrentWeather result = await controller.GetCurrentWeather(lat, lng);

            Assert.That(result.Temperature, Is.EqualTo(expectedTemp));
        }

        [Test]
        [TestCase(90.0, 0.0)]
        //[TestCase(-90.0, 0.0)]
        //[TestCase(0.0, 180.0)]
        //[TestCase(0.0, -180.0)]
        public async Task GetCurrentWeather_BoundaryCoordinates_Ok(decimal latitude, decimal longitude)
        {
            var mockClient = new Mock<IWeatherDataClient>();
            mockClient.Setup(c => c.LocationCurrentTemperature(latitude, longitude))
                      .ReturnsAsync(20.0m);

            var controller = new CurrentWeatherController(mockClient.Object);

            //if (latitude == -181 || longitude == 4) Assert.Warn($"{latitude} {longitude}");

            Assert.DoesNotThrowAsync(async () => await controller.GetCurrentWeather(latitude, longitude));
        }

        [Test]
        public async Task GetCurrentWeather_ApiReturns401_ThrowsApiCallException()
        {
            var mockClient = new Mock<IWeatherDataClient>();
            mockClient.Setup(c => c.LocationCurrentTemperature(It.IsAny<decimal>(), It.IsAny<decimal>()))
                      .ThrowsAsync(new ApiCallException("openweather returned bad status: 401"));

            var controller = new CurrentWeatherController(mockClient.Object);

            var ex = Assert.ThrowsAsync<ApiCallException>(async () =>
                await controller.GetCurrentWeather(10, 20));

            Assert.That(ex.Message, Does.Contain("401"));
        }

        [Test]
        public async Task GetCurrentWeather_PassesCoordinatesToClient()
        {
            var mockClient = new Mock<IWeatherDataClient>();
            var controller = new CurrentWeatherController(mockClient.Object);

            await controller.GetCurrentWeather(55.5m, 37.6m);

            mockClient.Verify(c => c.LocationCurrentTemperature(55.5m, 37.6m), Times.Once);
        }
    }
}
