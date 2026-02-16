using System.Text;
using MyApi.Model;
using Newtonsoft.Json;
using MyApi.Utils;
using MyApi.CwtModel;

namespace MyApi.Services
{
    public class StartupBackgroundService : IHostedService, IDisposable
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<StartupBackgroundService> _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private Timer _timer;

        private const string AUTH_ENDPOINT = "/api/v1/auth/shop";
        private const string SHOP_INFO_ENDPOINT = "/api/v1/sync/shop";

        public StartupBackgroundService(IServiceProvider serviceProvider, ILogger<StartupBackgroundService> logger, IHttpClientFactory httpClientFactory)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _httpClientFactory = httpClientFactory;
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Starting up background service...");

            // Run the task immediately on startup
            await RunStartupTaskAsync();

            _logger.LogInformation("Background service startup task completed.");
        }

        private async Task RunStartupTaskAsync()
        {
            _logger.LogInformation("Running startup tasks...");

            using (var scope = _serviceProvider.CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

                var cwtCloudUrl = configuration["CwtCloudURL"];
                var shopKey = configuration["ShopCredential:SHOP_KEY"];
                var shopSecret = configuration["ShopCredential:SHOP_SECRET"];

                if (string.IsNullOrWhiteSpace(cwtCloudUrl) || string.IsNullOrWhiteSpace(shopKey) || string.IsNullOrWhiteSpace(shopSecret))
                {
                    _logger.LogError("Missing required configuration values for CWT Cloud authentication.");
                    return;
                }

                var accessToken = await AuthenticateAsync(cwtCloudUrl, shopKey, shopSecret);
                if (accessToken == null)
                {
                    _logger.LogError("Authentication failed; unable to retrieve access token.");
                    return;
                }

                var httpClient = _httpClientFactory.CreateClient();
                httpClient.DefaultRequestHeaders.Authorization =
                    new System.Net.Http.Headers.AuthenticationHeaderValue(accessToken.Type, accessToken.Token);

                var shopInfo = await FetchShopInfoAsync(cwtCloudUrl, httpClient);

                if (shopInfo != null && shopInfo.Success && shopInfo.Data != null)
                {
                    // Initialize helper or service class for database updates
                    var updateService = new DatabaseUpdateUtils(context, _logger);
                    
                    // Update Shop
                    await updateService.UpdateShop(shopInfo.Data);

                    // Update Employees
                    await updateService.UpdateEmployees(shopInfo.Data.Employees,shopInfo.Data.Id);

                    // Update Machines
                    await updateService.UpdateMachines(shopInfo.Data.Machines,shopInfo.Data.Id);

                    await context.SaveChangesAsync();
                    _logger.LogInformation("Database updated successfully with shop info.");
                }
            }
        }

        private async Task<AccessToken?> AuthenticateAsync(string baseUrl, string shopKey, string shopSecret)
        {
            var httpClient = _httpClientFactory.CreateClient();
            var endpoint = $"{baseUrl}{AUTH_ENDPOINT}";
            var content = new StringContent(
                JsonConvert.SerializeObject(new { shopKey, shopSecret }),
                Encoding.UTF8,
                "application/json");

            try
            {
                var response = await httpClient.PostAsync(endpoint, content);

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError($"Authentication request failed with status code: {response.StatusCode}");
                    return null;
                }

                var responseContent = await response.Content.ReadAsStringAsync();
                var authResponse = JsonConvert.DeserializeObject<AuthResponse>(responseContent);

                if (authResponse == null || authResponse.AccessToken == null)
                {
                    _logger.LogError("Authentication response is invalid or missing the access token.");
                    return null;
                }

                return authResponse.AccessToken;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred during authentication.");
                return null;
            }
        }

        private async Task<ShopInfoResponse?> FetchShopInfoAsync(string baseUrl, HttpClient httpClient)
        {
            try
            {
                var shopInfoEndpoint = $"{baseUrl}{SHOP_INFO_ENDPOINT}";
                var response = await httpClient.GetAsync(shopInfoEndpoint);

                if (response.IsSuccessStatusCode)
                {
                    var responseContent = await response.Content.ReadAsStringAsync();

                    var jsonObj = JsonConvert.DeserializeObject<ShopInfoResponse>(responseContent);
                    
                    return jsonObj;
                }

                _logger.LogError($"Shop info request failed with status code: {response.StatusCode}");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "An error occurred while fetching shop information.");
                return null;
            }
        }

        public Task StopAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("Stopping background service...");
            _timer?.Change(Timeout.Infinite, 0);
            return Task.CompletedTask;
        }

        public void Dispose()
        {
            _timer?.Dispose();
        }
    }

    // AuthResponse models to deserialize authentication response
    public class AuthResponse
    {
        public bool Success { get; set; }
        public AccessToken AccessToken { get; set; }
    }

    public class AccessToken
    {
        public string Type { get; set; }
        public string Token { get; set; }
    }
}
