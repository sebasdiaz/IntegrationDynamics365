using DualWriteMapper.Api.Services;
using Microsoft.Azure.Cosmos;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

var builder = FunctionsApplication.CreateBuilder(args);

builder.ConfigureFunctionsWebApplication();

// Application Insights
builder.Services
    .AddApplicationInsightsTelemetryWorkerService()
    .ConfigureFunctionsApplicationInsights();

// Memory cache (30-min TTL for metadata responses)
builder.Services.AddMemoryCache();

// Named HttpClients — one per external system
builder.Services.AddHttpClient("FoClient", client =>
{
    var fo = builder.Configuration["FO_BASE_URL"]!.TrimEnd('/');
    client.BaseAddress = new Uri(fo);
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.DefaultRequestHeaders.Add("OData-MaxVersion", "4.0");
    client.DefaultRequestHeaders.Add("OData-Version", "4.0");
    client.Timeout = TimeSpan.FromSeconds(60);
});

builder.Services.AddHttpClient("DvClient", client =>
{
    var dv = builder.Configuration["DV_ORG_URL"]!.TrimEnd('/');
    client.BaseAddress = new Uri($"{dv}/api/data/v9.2/");
    client.DefaultRequestHeaders.Add("Accept", "application/json");
    client.DefaultRequestHeaders.Add("OData-MaxVersion", "4.0");
    client.DefaultRequestHeaders.Add("OData-Version", "4.0");
    client.Timeout = TimeSpan.FromSeconds(60);
});

// Cosmos DB client (Managed Identity preferred; falls back to endpoint+key for local dev)
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var endpoint = config["COSMOS_ENDPOINT"]!;

    // In Azure: use Managed Identity (DefaultAzureCredential via CosmosClient overload)
    // Locally: Cosmos emulator or key-based (set COSMOS_KEY in local.settings)
    var cosmosKey = config["COSMOS_KEY"];
    if (!string.IsNullOrEmpty(cosmosKey))
    {
        return new CosmosClient(endpoint, cosmosKey, new CosmosClientOptions
        {
            SerializerOptions = new CosmosSerializationOptions
            {
                PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase
            }
        });
    }

    // Managed Identity path (Azure deployment)
    return new CosmosClient(endpoint, new Azure.Identity.DefaultAzureCredential(), new CosmosClientOptions
    {
        SerializerOptions = new CosmosSerializationOptions
        {
            PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase
        }
    });
});

// Domain services
builder.Services.AddSingleton<IFoMetadataService, FoMetadataService>();
builder.Services.AddSingleton<IDataverseMetadataService, DataverseMetadataService>();
builder.Services.AddSingleton<IMappingRepository, CosmosDbMappingRepository>();

builder.Build().Run();
