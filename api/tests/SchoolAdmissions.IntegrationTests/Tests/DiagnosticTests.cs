using FluentAssertions;
using EventFlow;
using EventFlow.Configuration;
using EventFlow.Queries;
using EventFlow.ReadStores.InMemory;
using Microsoft.Extensions.DependencyInjection;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.IntegrationTests.Fixtures;
using System.Text.Json;

namespace SchoolAdmissions.IntegrationTests.Tests;

/// <summary>
/// Diagnostic test to understand read model query behavior.
/// </summary>
public sealed class DiagnosticTests(AdmissionsApiFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task DiagnosticTest_ReadModelAfterEachStep()
    {
        // Check service instances from DI
        using var scope = factory.Services.CreateScope();
        var sp = scope.ServiceProvider;
        var commandBusFromDi = sp.GetService<ICommandBus>();
        var queryProcessorFromDi = sp.GetService<IQueryProcessor>();
        var rootResolverFromDi = sp.GetService<IRootResolver>();
        
        Console.WriteLine($"[DIAG] ICommandBus from DI: {commandBusFromDi?.GetHashCode()} ({commandBusFromDi?.GetType().Name})");
        Console.WriteLine($"[DIAG] IQueryProcessor from DI: {queryProcessorFromDi?.GetHashCode()} ({queryProcessorFromDi?.GetType().Name})");
        Console.WriteLine($"[DIAG] IRootResolver from DI: {rootResolverFromDi?.GetHashCode()} ({rootResolverFromDi?.GetType().Name})");

        // Step 1: Start via HTTP (which uses controller's ICommandBus)
        var startResp = await Client.StartAdmissionAsync(ValidStartRequest());
        startResp.IsSuccessStatusCode.Should().BeTrue("start should succeed");
        var id = startResp.Content!.AdmissionId;
        Console.WriteLine($"[DIAG] StartBody: AdmId='{id}', Status='{startResp.Content.Status}'");
        id.Should().NotBeNullOrEmpty("AdmissionId must be set");

        // Query the in-memory store directly from the SAME DI that the controller uses
        // (via IRootResolver which is the testResolver)
        if (rootResolverFromDi != null)
        {
            try
            {
                var asm = typeof(ICommandBus).Assembly;
                var iStore = asm.GetExportedTypes().First(t => t.Name == "IInMemoryReadStore`1")
                    .MakeGenericType(typeof(AdmissionReadModel));
                var storeInstance = rootResolverFromDi.Resolve(iStore);
                // Get the stored value
                Console.WriteLine($"[DIAG] InMemoryReadStore hash: {storeInstance?.GetHashCode()}");
                
                // Get the _readModels field via reflection
                var field = storeInstance?.GetType().GetField("_readModels", 
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                var models = field?.GetValue(storeInstance) as System.Collections.IDictionary;
                Console.WriteLine($"[DIAG] _readModels count: {models?.Count} (has key '{id}': {models?.Contains(id)})");
                
                if (models != null && models.Contains(id))
                {
                    var envelope = models[id];
                    Console.WriteLine($"[DIAG] Envelope type: {envelope?.GetType().Name}");
                    // Get ReadModel from envelope
                    var rmProp = envelope?.GetType().GetProperty("ReadModel");
                    var rm = rmProp?.GetValue(envelope);
                    Console.WriteLine($"[DIAG] Stored ReadModel: {(rm != null ? JsonSerializer.Serialize(rm) : "NULL")}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[DIAG] Error accessing store: {ex.Message}");
            }
        }

        // Read via HTTP GET
        var getAfterStart = await Client.GetAdmissionAsync(id);
        Console.WriteLine($"[DIAG] GET HTTP={getAfterStart.StatusCode}");
        Console.WriteLine($"[DIAG] GET body={JsonSerializer.Serialize(getAfterStart.Content)}");

        // Now call QueryProcessor DIRECTLY (not via HTTP) using the DI-registered instance
        if (queryProcessorFromDi != null)
        {
            var queryType = typeof(EventFlow.Queries.ReadModelByIdQuery<AdmissionReadModel>);
            var query = Activator.CreateInstance(queryType, id);
            var processMethod = queryProcessorFromDi.GetType().GetMethod("ProcessAsync");
            // Use the typed overload
            var directResult = await queryProcessorFromDi.ProcessAsync(
                new EventFlow.Queries.ReadModelByIdQuery<AdmissionReadModel>(id), 
                CancellationToken.None);
            Console.WriteLine($"[DIAG] Direct QueryProcessor result: {(directResult != null ? JsonSerializer.Serialize(directResult) : "NULL")}");
        }
        
        getAfterStart.Content!.AdmissionId.Should().Be(id, "Read model AdmissionId should match");
    }
}
