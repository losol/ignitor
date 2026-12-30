/*
 * Copyright (c) 2026, Incendi <info@incendi.no>
 *
 * SPDX-License-Identifier: BSD-3-Clause
 */

using System.Net;
using System.Net.Http.Headers;
using System.Text;

using FluentAssertions;

using Hl7.Fhir.Model;
using Hl7.Fhir.Serialization;

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

using Xunit;

// Avoid clash with Hl7.Fhir.Model.Task
using Task = System.Threading.Tasks.Task;

namespace Ignis.Api.Tests;

/// <summary>The server with <c>StoreSettings:Provider</c> set to <c>None</c>.</summary>
[Collection("IntegrationTests")]
public class NoFhirStoreTests : IClassFixture<IntegrationFixture>, IAsyncLifetime
{
    private readonly IntegrationFixture _fixture;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public NoFhirStoreTests(IntegrationFixture fixture)
    {
        _fixture = fixture;
        _factory = fixture.Factory.WithWebHostBuilder(builder =>
            builder.UseSetting("StoreSettings:Provider", "None"));
        _client = _factory.CreateClient();
    }

    public async ValueTask InitializeAsync() =>
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", await _fixture.GetClientCredentialsTokenAsync(CT));

    public async ValueTask DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    private static CancellationToken CT => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Validate_ReportsProfileViolations()
    {
        // Parses fine, but violates the vital-signs profile.
        using var content = new StringContent(
            """{"resourceType":"Observation","status":"final","code":{"text":"x"}}""",
            Encoding.UTF8, "application/fhir+json");

        var response = await _client.PostAsync(
            "/fhir/Observation/$validate?profile=http://hl7.org/fhir/StructureDefinition/vitalsigns", content, CT);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var outcome = await ReadAsync<OperationOutcome>(response);
        outcome.Issue.Should().Contain(issue => issue.Severity == OperationOutcome.IssueSeverity.Error);
    }

    [Fact]
    public async Task Expand_ByUrl_ReturnsCodes()
    {
        var response = await _client.GetAsync(
            "/fhir/ValueSet/$expand?url=http://hl7.org/fhir/ValueSet/administrative-gender", CT);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ReadAsync<ValueSet>(response)).Expansion!.Contains.Should().HaveCount(4);
    }

    [Theory]
    [InlineData("GET", "Patient")]
    [InlineData("GET", "Patient/1")]
    [InlineData("GET", "_history")]
    [InlineData("GET", "ValueSet/1/$expand")]
    [InlineData("GET", "$archive-import")]
    [InlineData("POST", "Patient")]
    [InlineData("POST", "$clear-store")]
    [InlineData("POST", "$rebuild-index")]
    public async Task StoreEndpoint_ReturnsNotFound(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), $"/fhir/{path}");

        var response = await _client.SendAsync(request, CT);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Metadata_AdvertisesNoStoreCapabilities()
    {
        var response = await _client.GetAsync("/fhir/metadata", CT);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var rest = (await ReadAsync<CapabilityStatement>(response)).Rest.Should().ContainSingle().Subject;
        rest.Interaction.Should().BeEmpty();
        rest.Operation.Should().ContainSingle(operation => operation.Name == "packages");
        rest.Resource.Should().NotBeEmpty().And.OnlyContain(resource =>
            resource.Interaction.Count == 0 && resource.SearchParam.Count == 0 && resource.Versioning == null);
        rest.Resource.Should().Contain(resource => resource.SupportedProfile.Any());
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response) where T : Resource =>
        new FhirJsonDeserializer().Deserialize<T>(await response.Content.ReadAsStringAsync(CT));
}
