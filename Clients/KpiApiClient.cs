using CrewPromotion.Worker.Models;
using Microsoft.Extensions.Caching.Memory;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Net;
using System.Text;

namespace CrewPromotion.Worker.Clients
{
    public class KpiApiClient : IKpiApiClient
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IMemoryCache _cache;
        private readonly ILogger<KpiApiClient> _logger;
        private readonly string _apiUrl;
        private readonly string _apiKey;

        public KpiApiClient(
            IHttpClientFactory httpClientFactory,
            IMemoryCache cache,
            IConfiguration configuration,
            ILogger<KpiApiClient> logger)
        {
            _httpClientFactory = httpClientFactory;
            _cache = cache;
            _logger = logger;

            _apiUrl = configuration["PMSkpiApiIntegrationSettings:BaseUrl"]
                ?? throw new InvalidOperationException("PMSkpiApiIntegrationSettings:BaseUrl is missing.");
            _apiKey = configuration["PMSkpiApiIntegrationSettings:ApiKey"]
                ?? throw new InvalidOperationException("PMSkpiApiIntegrationSettings:ApiKey is missing.");
        }

        public async Task<List<EmployeeResponse>> GetEmployeeDataAsync(
            List<string> employeeIds, CancellationToken cancellationToken = default)
        {
            if (employeeIds.Count == 0) return [];

            var cacheKey = $"kpi_data_{employeeIds.Count}_{string.Join("_", employeeIds.Take(7).OrderBy(x => x))}";

            if (_cache.TryGetValue(cacheKey, out List<EmployeeResponse>? cached) && cached != null)
                return cached;

            var result = new List<EmployeeResponse>(employeeIds.Count);
            var client = _httpClientFactory.CreateClient("KpiApi");
            const int chunkSize = 100;
            bool hasTransientFailure = false;

            for (int i = 0; i < employeeIds.Count; i += chunkSize)
            {
                var chunk = employeeIds.Skip(i).Take(chunkSize).ToList();
                try
                {
                    var jsonRequest = JsonConvert.SerializeObject(new EmployeeRequest { EmployeeIds = chunk });
                    using var request = new HttpRequestMessage(HttpMethod.Post, _apiUrl);
                    request.Headers.Add("APIKEY", _apiKey);
                    request.Content = new StringContent(jsonRequest, Encoding.UTF8, "application/json");

                    using var response = await client.SendAsync(request, cancellationToken);

                    if (response.StatusCode == HttpStatusCode.NotFound)
                    {
                        // API returns 404 when no employees in this batch have KPI records
                        continue;
                    }

                    if (!response.IsSuccessStatusCode)
                    {
                        hasTransientFailure = true;
                        var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
                        _logger.LogError(
                            "KPI API returned {StatusCode} for chunk starting at index {Index}. Body: {Body}",
                            (int)response.StatusCode, i, errorBody);
                        continue;
                    }

                    var jsonResponse = await response.Content.ReadAsStringAsync(cancellationToken);
                    var chunkData = JsonConvert.DeserializeObject<List<EmployeeResponse>>(jsonResponse);
                    if (chunkData != null) result.AddRange(chunkData);
                }
                catch (Exception ex)
                {
                    hasTransientFailure = true;
                    _logger.LogError(ex, "KPI API request failed for chunk starting at index {Index}", i);
                }
            }

            // Only cache for 24h if no unexpected errors occurred
            if (!hasTransientFailure)
            {
                _cache.Set(cacheKey, result, TimeSpan.FromDays(1));
            }

            return result;
        }
    }
}
