using Aguacongas.TheIdServer.Options.OpenTelemetry;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Metrics;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using Xunit;

namespace Aguacongas.TheIdServer.Test.Extensions
{
    public class MeterProviderBuilderExtensionsTest
    {
        [Fact]
        public void AddTheIdServerMetrics_should_add_exporters()
        {
            using var provider = Sdk.CreateMeterProviderBuilder()
                .AddTheIdServerMetrics(new OpenTelemetryOptions
                {
                    Metrics = new MetricsOptions
                    {
                        Console = new ConsoleOptions(),
                        OpenTelemetryProtocol = new OtlpExporterOptions(),
                        Prometheus = new PrometheusOptions()
                    }
                }).Build();

            Assert.NotNull(provider);
        }

        [Fact]
        public async Task AddTheIdServerMetrics_should_use_configured_prometheus_http_listener_prefixes()
        {
            var port = GetAvailablePort();
            var prefix = $"http://127.0.0.1:{port}/";
            using var provider = Sdk.CreateMeterProviderBuilder()
                .AddTheIdServerMetrics(new OpenTelemetryOptions
                {
                    Metrics = new MetricsOptions
                    {
                        Prometheus = new PrometheusOptions
                        {
                            StartHttpListener = true,
                            HttpListenerPrefixes = new[] { prefix },
                            ScrapeEndpointPath = "/metrics"
                        }
                    }
                })
                .Build();

            using var client = new HttpClient();
            using var response = await client.GetAsync($"{prefix}metrics");

            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        private static int GetAvailablePort()
        {
            using var listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            return ((IPEndPoint)listener.LocalEndpoint).Port;
        }
    }
}
