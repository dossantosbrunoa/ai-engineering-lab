using System.Reflection;
using AiEngineeringLab.Tests.TestSupport;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AiEngineeringLab.Tests.Unit.Architecture;

/// <summary>
/// The interfaces of <c>Application/Interfaces/</c>, the runners and how both are registered (ADR-021). New features are
/// checked with no change here.
/// </summary>
public sealed class DependencyInjectionTests
{
    private static readonly Type[] FeatureTypes = [.. typeof(Program).Assembly.GetTypes()
        .Where(type => type.Namespace?.StartsWith(FeatureSource.FeaturesNamespace + ".", StringComparison.Ordinal) == true)];

    private static readonly Type[] Interfaces = [.. FeatureTypes.Where(type => type.IsInterface)];

    private static readonly Type[] Runners = [.. FeatureTypes.Where(type => !type.IsNested && type.Name.EndsWith("Runner", StringComparison.Ordinal))];

    [Fact]
    public void Interfaces_BelongToApplicationAndAreNamedAfterTheirClassInInfrastructure()
    {
        Assert.NotEmpty(Interfaces);
        AssertNone(Interfaces
            .Where(contract => !contract.Namespace!.EndsWith(".Application.Interfaces", StringComparison.Ordinal) || ImplementationOf(contract) is null)
            .Select(contract => $"{contract.FullName} is not in Application/Interfaces/, or no class in Infrastructure/ has its name without the I and implements it"));
    }

    [Fact]
    public void Interfaces_ExposeNoQueryableOrDatabaseDriverType()
    {
        AssertNone(
            from contract in Interfaces
            from method in contract.GetMethods()
            from type in method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType).SelectMany(WithArguments)
            where typeof(IQueryable).IsAssignableFrom(type)
                || type.Namespace?.Split('.') is ["Npgsql", ..] or ["Pgvector", ..] or ["Microsoft", "EntityFrameworkCore", ..]
            select $"{contract.FullName}.{method.Name} exposes {type}");
    }

    [Fact]
    public void Runners_AreSealedInstanceClassesInApplicationWithoutInterface()
    {
        Assert.NotEmpty(Runners);
        // The compiler makes a static class abstract and sealed.
        AssertNone(Runners
            .Where(runner => runner.IsAbstract || !runner.IsSealed || runner.GetInterfaces().Length > 0
                || !runner.Namespace!.EndsWith(".Application", StringComparison.Ordinal))
            .Select(runner => $"{runner.FullName} is static, not sealed, outside Application/ or has an interface"));
    }

    [Fact]
    public void Runners_AreRegisteredAsScoped()
    {
        var services = RegisteredServices();
        AssertNone(Runners
            .Where(runner => services.Where(service => service.ServiceType == runner).ToList() is not [{ Lifetime: ServiceLifetime.Scoped }])
            .Select(runner => $"{runner.FullName} is not registered once with AddScoped"));
    }

    [Fact]
    public void InfrastructureClasses_AreRegisteredOnlyByTheirInterface()
    {
        var services = RegisteredServices();
        AssertNone(Interfaces
            .Where(contract => services.All(service => service.ServiceType != contract)
                || services.Any(service => service.ServiceType == ImplementationOf(contract)))
            .Select(contract => $"{contract.FullName} is not registered, or its class is also registered by itself"));
    }

    private static Type? ImplementationOf(Type contract) => FeatureTypes.SingleOrDefault(type =>
        type.IsClass && "I" + type.Name == contract.Name && contract.IsAssignableFrom(type)
        && type.Namespace!.StartsWith(contract.Namespace!.Replace(".Application.Interfaces", ".Infrastructure"), StringComparison.Ordinal));

    private static IEnumerable<Type> WithArguments(Type type) => type.HasElementType
        ? WithArguments(type.GetElementType()!)
        : type.GetGenericArguments().SelectMany(WithArguments).Append(type);

    /// <summary>What every <c>Add&lt;Feature&gt;</c> of the <c>&lt;Feature&gt;Endpoints</c> classes registers, with the default options.</summary>
    private static ServiceCollection RegisteredServices()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        var registrations = FeatureTypes
            .Where(type => type.Name.EndsWith("Endpoints", StringComparison.Ordinal))
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(method => method.Name.StartsWith("Add", StringComparison.Ordinal));
        foreach (var registration in registrations)
        {
            object[] arguments = [.. registration.GetParameters().Select(parameter =>
                parameter.ParameterType == typeof(IServiceCollection) ? (object)services : configuration)];
            registration.Invoke(null, arguments);
        }

        return services;
    }

    private static void AssertNone(IEnumerable<string> violations)
    {
        var found = violations.ToList();
        Assert.True(found.Count == 0, "See ADR-021 and \"Backend feature layout\" in CLAUDE.md:\n" + string.Join('\n', found));
    }
}
