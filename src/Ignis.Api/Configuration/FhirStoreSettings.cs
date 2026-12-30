/*
 * Copyright (c) 2026, Incendi <info@incendi.no>
 *
 * SPDX-License-Identifier: BSD-3-Clause
 */

using Spark.Engine;

namespace Ignis.Api.Configuration;

/// <summary>The database behind the FHIR store.</summary>
public enum FhirStoreProvider
{
    MongoDB,

    /// <summary>No FHIR store: only operations that work from the FHIR packages are served.</summary>
    None,
}

/// <summary>Bound from the <c>StoreSettings</c> configuration section.</summary>
public sealed class FhirStoreSettings : StoreSettings
{
    public FhirStoreProvider Provider { get; set; } = FhirStoreProvider.MongoDB;

    public bool HasStore => Provider != FhirStoreProvider.None;
}
