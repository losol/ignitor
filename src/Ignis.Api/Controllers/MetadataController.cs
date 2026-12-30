/*
 * Copyright (c) 2026, Incendi <info@incendi.no>
 *
 * SPDX-License-Identifier: BSD-3-Clause
 */

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Cors;
using Microsoft.AspNetCore.Mvc;

using Spark.Engine.Core;
using Spark.Engine.Service.FhirServiceExtensions;

namespace Ignis.Api.Controllers;

/// <summary>The server's CapabilityStatement.</summary>
[Route("fhir"), ApiController, EnableCors, AllowAnonymous]
public class MetadataController(ICapabilityStatementService capabilityStatement) : ControllerBase
{
    /// <summary>Get the server's CapabilityStatement (conformance metadata).</summary>
    [HttpGet, Route("metadata"), Tags("System")]
    public FhirResponse Metadata() => Respond.WithResource(capabilityStatement.GetSparkCapabilityStatement());

    /// <summary>Get the server's CapabilityStatement via HTTP OPTIONS.</summary>
    [HttpOptions, Route(""), Tags("System")]
    public FhirResponse Options() => Respond.WithResource(capabilityStatement.GetSparkCapabilityStatement());
}
