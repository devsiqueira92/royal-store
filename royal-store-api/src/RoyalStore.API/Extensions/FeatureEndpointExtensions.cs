using Microsoft.Extensions.Options;
using RoyalStore.Application.Common;

namespace RoyalStore.API.Extensions;

public static class FeatureEndpointExtensions
{
    /// <summary>404 while the fiscal feature is off, as if the endpoint did not exist.</summary>
    public static TBuilder RequireFiscalFeature<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(async (context, next) =>
            context.HttpContext.RequestServices.GetRequiredService<IOptions<FeatureOptions>>().Value.Fiscal
                ? await next(context)
                : TypedResults.NotFound());
}
