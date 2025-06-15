// =============================================================================
// Author: Vladyslav Zaiets | https://sarmkadan.com
// CTO & Software Architect
// =============================================================================

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Zaiets.ClaudeClient.Extensions;

/// <summary>Extension methods for registering <see cref="ClaudeClient"/> with Microsoft DI.</summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="ClaudeClient"/> as a singleton using default options.
    /// The API key is resolved from the <c>ANTHROPIC_API_KEY</c> environment variable.
    /// </summary>
    /// <example>
    /// <code>
    /// builder.Services.AddClaudeClient();
    /// </code>
    /// </example>
    public static IServiceCollection AddClaudeClient(this IServiceCollection services)
        => services.AddClaudeClient(_ => { });

    /// <summary>
    /// Registers <see cref="ClaudeClient"/> as a singleton with custom configuration.
    /// </summary>
    /// <example>
    /// <code>
    /// builder.Services.AddClaudeClient(opts =>
    /// {
    ///     opts.ApiKey = configuration["Anthropic:ApiKey"];
    ///     opts.DefaultModel = ClaudeModels.Opus4;
    ///     opts.MaxRetries = 3;
    /// });
    /// </code>
    /// </example>
    public static IServiceCollection AddClaudeClient(
        this IServiceCollection services,
        Action<ClaudeClientOptions> configureOptions)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configureOptions);

        services.AddHttpClient<ClaudeClient>((sp, http) =>
        {
            var opts = new ClaudeClientOptions();
            configureOptions(opts);

            http.BaseAddress = new Uri(opts.BaseUrl);
            http.DefaultRequestHeaders.Add("x-api-key", opts.ResolvedApiKey);
            http.DefaultRequestHeaders.Add("anthropic-version", opts.ApiVersion);
            http.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        });

        services.AddSingleton(sp =>
        {
            var opts = new ClaudeClientOptions();
            configureOptions(opts);

            var http = sp.GetRequiredService<IHttpClientFactory>().CreateClient(nameof(ClaudeClient));
            var logger = sp.GetService<ILogger<ClaudeClient>>();

            return new ClaudeClient(http, opts, logger);
        });

        return services;
    }
}
