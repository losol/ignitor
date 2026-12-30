/*
 * Copyright (c) 2026, Incendi <info@incendi.no>
 *
 * SPDX-License-Identifier: BSD-3-Clause
 */

using Ignis.Api.Configuration;
using Ignis.Api.Conventions;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection.Extensions;

using Spark.Engine.Service;
using Spark.Store.MongoDB.Extensions;

namespace Ignis.Api.Extensions;

/// <summary>
/// Registers the Spark FHIR store. 
/// </summary>
public static class FhirStoreExtensions
{
    /// <summary>
    /// Binds <see cref="FhirStoreSettings"/> from the <c>StoreSettings</c> section and registers the store
    /// of the configured provider.
    /// </summary>
    public static FhirStoreSettings AddFhirStore(this IServiceCollection services, IConfiguration configuration)
    {
        var storeSettings = new FhirStoreSettings();
        configuration.Bind("StoreSettings", storeSettings);

        switch (storeSettings.Provider)
        {
            case FhirStoreProvider.MongoDB:
                services.AddMongoFhirStore(storeSettings);
                break;
            case FhirStoreProvider.None:
                break;
            default:
                throw new InvalidConfigurationException($"Unknown StoreSettings:Provider '{storeSettings.Provider}'.");
        }

        services.AddSingleton(storeSettings);
        return storeSettings;
    }

    /// <summary>
    /// Leaves out everything that needs a FHIR store. Call <em>after</em> <c>AddFhirWithMvc</c>, which
    /// registers Spark's FHIR service whether there is a store or not.
    /// </summary>
    public static void RemoveFhirStoreFeatures(this WebApplicationBuilder builder)
    {
        builder.Services.RemoveAll<IFhirService>();
        builder.Services.Configure<MvcOptions>(options =>
            options.Conventions.Add(new RemoveFhirStoreEndpointsConvention()));

        // Spark's other store-backed services stay registered but unused, and would fail ValidateOnBuild,
        // which is on by default in Development.
        builder.Host.UseDefaultServiceProvider((context, options) =>
        {
            options.ValidateScopes = context.HostingEnvironment.IsDevelopment();
            options.ValidateOnBuild = false;
        });
    }
}
