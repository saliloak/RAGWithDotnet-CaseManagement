using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace IcmChatAPI;

public static class OllamaResilianceHandlersExtensions
{
    /// <summary>
    /// Tunes the standard resilience handler for slow, long-running LLM calls to Ollama.
    /// </summary>
    /// <remarks>
    /// AddServiceDefaults() already adds the standard resilience handler to every HttpClient
    /// (10s per-attempt / 30s total timeouts, which are far too short for local LLM inference).
    /// Calling AddStandardResilienceHandler() a second time would stack two pipelines, and the
    /// outer 30s default would still cut requests off. So instead of adding another handler,
    /// this reconfigures the options the existing handler uses.
    /// Must be called after builder.AddServiceDefaults().
    /// </remarks>
    [Experimental("EXTEXP0001")]
    public static IServiceCollection AddOllamaResilianceHandlers(this IServiceCollection services)
    {
        services.ConfigureHttpClientDefaults(httpClientBuilder =>
        {
            httpClientBuilder
                .RemoveAllResilienceHandlers()
                .AddStandardResilienceHandler(options =>
                {
                    // Time allowed for a single attempt (until response headers arrive for streaming calls).
                    // Local models, especially on CPU or on a cold start that loads the model, can take minutes.
                    options.AttemptTimeout.Timeout = TimeSpan.FromMinutes(5); //Timeout for a single attempt
                    options.CircuitBreaker.SamplingDuration = TimeSpan.FromMinutes(10);
                    options.TotalRequestTimeout.Timeout = TimeSpan.FromMinutes(10);
                });
        });

        return services;
    }
}
