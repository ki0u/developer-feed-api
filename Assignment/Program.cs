using Assignment.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddHttpClient("GitHub", client =>
{
    client.BaseAddress = new Uri("https://api.github.com/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Assignment/1.0");
    client.Timeout = TimeSpan.FromSeconds(15);
}).AddHttpMessageHandler(services => new ProviderRequestHandler("github", services.GetRequiredService<RequestStatistics>()));
builder.Services.AddHttpClient("DevTo", client =>
{
    client.BaseAddress = new Uri("https://dev.to/api/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Assignment/1.0");
    client.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.forem.api-v1+json");
    client.Timeout = TimeSpan.FromSeconds(10);
}).AddHttpMessageHandler(services => new ProviderRequestHandler("dev-to", services.GetRequiredService<RequestStatistics>()));
builder.Services.AddHttpClient("StackOverflow", client =>
{
    client.BaseAddress = new Uri("https://api.stackexchange.com/2.3/");
    client.Timeout = TimeSpan.FromSeconds(15);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("Assignment/1.0");
})
.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
{
    AutomaticDecompression = System.Net.DecompressionMethods.GZip
        | System.Net.DecompressionMethods.Deflate
}).AddHttpMessageHandler(services => new ProviderRequestHandler("stack-overflow", services.GetRequiredService<RequestStatistics>()));
builder.Services.AddScoped<GitHubFeedSource>();
builder.Services.AddScoped<StackOverflowFeedSource>();
builder.Services.AddScoped<DevArticlesFeedSource>();
builder.Services.AddScoped<IFeedSource>(services => services.GetRequiredService<GitHubFeedSource>());
builder.Services.AddScoped<IFeedSource>(services => services.GetRequiredService<StackOverflowFeedSource>());
builder.Services.AddScoped<IFeedSource>(services => services.GetRequiredService<DevArticlesFeedSource>());
builder.Services.AddMemoryCache();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<FeedCache>();
builder.Services.AddSingleton<RequestStatistics>();
builder.Services.AddScoped<FeedAggregator>();
builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
