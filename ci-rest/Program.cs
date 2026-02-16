namespace MyApi
{
    public class Program
    {
        public static void Main(string[] args)
        {
            CreateHostBuilder(args).Build().Run();
        }

         //*********************************************************  

        public static IHostBuilder CreateHostBuilder(string[] args) =>
            Host.CreateDefaultBuilder(args)
                .ConfigureAppConfiguration((context, config) =>
                {
                    config.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
                          .AddJsonFile($"appsettings.{context.HostingEnvironment.EnvironmentName}.json", optional: true)
                          .AddEnvironmentVariables(); // Add environment variables to the configuration sources
                })
                .ConfigureWebHostDefaults(webBuilder =>
                {
                    webBuilder.UseStartup<Startup>();
                    // webBuilder.UseKestrel();

                    // * Use only configuration from appsettings.json
                    webBuilder.ConfigureKestrel((context, options) =>
                    {
                        var kestrelConfig = context.Configuration.GetSection("Kestrel");

                        // Clone the configuration and inject the certPass
                        var kestrelDict = new Dictionary<string, string>();
                        foreach (var kvp in kestrelConfig.AsEnumerable())
                        {
                            kestrelDict[kvp.Key] = kvp.Value;
                        }

                        // Dynamically add or override the certificate password
                        kestrelDict["Kestrel:Endpoints:Https:Certificate:Password"] = "cwt@self999";

                        // Build a new configuration from the updated dictionary
                        var modifiedConfiguration = new ConfigurationBuilder()
                            .AddInMemoryCollection(kestrelDict)
                            .Build();

                        // Pass the updated configuration to Kestrel
                        options.Configure(modifiedConfiguration.GetSection("Kestrel"));
                    });
                });
          //*********************************************************
    }
}
