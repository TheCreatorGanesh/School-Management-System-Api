using EventFlow;
using EventFlow.Configuration;
using EventFlow.Extensions;
using EventFlow.Queries;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using SchoolAdmissions.Application.Commands;
using SchoolAdmissions.Application.Handlers;
using SchoolAdmissions.Application.ReadModels;
using SchoolAdmissions.Domain.Events;

namespace SchoolAdmissions.IntegrationTests.Fixtures;

/// <summary>
/// A <see cref="WebApplicationFactory{TProgram}"/> that replaces the production
/// PostgreSQL event store with EventFlow's built-in <b>in-memory event store</b>
/// (the default when no persistence is configured).
///
/// How it works:
///   1. Sets ASPNETCORE_ENVIRONMENT=Testing so that Program.cs skips registering
///      the production PostgreSQL resolver entirely (no DB connection required).
///   2. Uses ConfigureTestServices (runs AFTER Program.cs) to add the test resolver
///      with in-memory events + in-memory read store.
///   3. All events, read models, and the command/query bus share the SAME resolver
///      instance, ensuring a consistent view of application state across the request.
///   4. Refit clients communicate over the real (in-process) test server, exercising
///      the full ASP.NET Core middleware pipeline (routing, model binding, error handling).
///
/// Benefits:
///   ✓ No external dependencies — tests are fully self-contained.
///   ✓ Each factory instance gets a clean, isolated event store.
///   ✓ Fast — no file I/O for event storage.
/// </summary>
public sealed class AdmissionsApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Signal Program.cs to skip AddSchoolAdmissionsEventFlow (no PostgreSQL needed)
        builder.UseEnvironment("Testing");

        // ConfigureTestServices runs AFTER all of Program.cs's service registrations,
        // so our test resolver is the last (winning) registration.
        builder.ConfigureTestServices(services =>
        {
            // ── Build a fully in-memory EventFlow resolver ────────────────────
            // By default EventFlow uses InMemoryEventPersistence (no file I/O).
            // All events, state, and read models live in this single resolver.
            var testResolver = EventFlowOptions.New
                .AddEvents(typeof(AdmissionApplicationStarted).Assembly)
                .AddCommands(typeof(StartAdmissionCommand).Assembly)
                .AddCommandHandlers(typeof(StartAdmissionCommandHandler).Assembly)
                .UseInMemoryReadStoreFor<AdmissionReadModel>()
                .CreateResolver(validateRegistrations: false);

            // ── Bridge the three services that controllers depend on ───────────
            // ICommandBus  → dispatches commands → updates InMemoryReadStore
            // IQueryProcessor → runs queries    → reads from InMemoryReadStore
            // Both use the same testResolver so they share the same store instance.
            services.AddSingleton<IRootResolver>(testResolver);
            services.AddSingleton(testResolver.Resolve<ICommandBus>());
            services.AddSingleton(testResolver.Resolve<IQueryProcessor>());
        });
    }
}
