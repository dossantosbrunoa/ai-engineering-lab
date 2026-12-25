using System.Reflection;
using AiEngineeringLab.Application.Concurrency;
using AiEngineeringLab.Application.Errors;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AiEngineeringLab.Tests.Unit.Architecture;

/// <summary>
/// The use cases, the interfaces for external access and how both are registered (ADR-022). New labs are checked with no
/// change here.
/// </summary>
public sealed class LayerServicesTests
{
    private static readonly Assembly Api = typeof(Program).Assembly;

    private static readonly Assembly Infrastructure = Assembly.Load("AiEngineeringLab.Infrastructure");

    private static readonly Type[] ApplicationTypes = [.. typeof(LabError).Assembly.GetTypes().Where(type => !type.IsNested)];

    private static readonly Type[] Interfaces = [.. ApplicationTypes.Where(type => type.IsInterface)];

    private static readonly Type[] UseCases = [.. ApplicationTypes.Where(type => type.Name.EndsWith("UseCase", StringComparison.Ordinal))];

    /// <summary>The classes that coordinate an operation: those of the labs and the reusable ones.</summary>
    private static readonly Type[] Operations = [.. UseCases, .. ApplicationTypes.Where(type => type.Name.EndsWith("Service", StringComparison.Ordinal))];

    /// <summary>
    /// What only the operations and the API use: an external resource returns data or a stable code, and the use case makes
    /// the error of it.
    /// </summary>
    private static readonly HashSet<string> OnlyForOperations = [.. Operations.Select(NameOf), nameof(LabError), NameOf(typeof(Outcome<>))];

    [Fact]
    public void Operations_AreSealedInstanceClassesWithoutInterface()
    {
        Assert.NotEmpty(UseCases);
        // The compiler makes a static class abstract and sealed.
        AssertNone(Operations
            .Where(operation => operation.IsAbstract || !operation.IsSealed || operation.GetInterfaces().Length > 0)
            .Select(operation => $"{operation.FullName} is static, not sealed or has an interface"));
    }

    [Fact]
    public void Operations_DoNotReceiveAUseCase()
    {
        AssertNone(
            from operation in Operations
            from constructor in operation.GetConstructors()
            from parameter in constructor.GetParameters()
            where UseCases.Contains(parameter.ParameterType)
            select $"{operation.FullName} uses {parameter.ParameterType.Name}");
    }

    [Fact]
    public void Gates_AreRegisteredOnceForTheWholeApplication()
    {
        var gates = ApplicationTypes.Where(type => type.IsSubclassOf(typeof(OperationGate))).ToList();
        Assert.NotEmpty(gates);
        var services = RegisteredServices();
        // With another lifetime, each request would have its own gate, and nothing would be locked.
        AssertNone(gates
            .Where(gate => services.Where(service => service.ServiceType == gate).ToList() is not [{ Lifetime: ServiceLifetime.Singleton }])
            .Select(gate => $"{gate.FullName} is not registered once with AddSingleton"));
    }

    [Fact]
    public void UseCases_AreInTheFolderOfTheirLab()
    {
        AssertNone(UseCases
            .Where(useCase => !useCase.Namespace!.StartsWith("AiEngineeringLab.Application.UseCases.", StringComparison.Ordinal))
            .Select(useCase => $"{useCase.FullName} is not in UseCases/<Lab>/"));
    }

    [Fact]
    public void Operations_AreRegisteredAsScoped()
    {
        var services = RegisteredServices();
        AssertNone(Operations
            .Where(operation => services.Where(service => service.ServiceType == operation).ToList() is not [{ Lifetime: ServiceLifetime.Scoped }])
            .Select(operation => $"{operation.FullName} is not registered once with AddScoped"));
    }

    [Fact]
    public void Interfaces_AreImplementedInInfrastructureByTheClassWithTheirName()
    {
        AssertNone(Interfaces
            .Where(contract => ImplementationOf(contract) is null)
            .Select(contract => $"{contract.FullName}: no class of Infrastructure has its name without the I and implements it"));
    }

    [Fact]
    public void Interfaces_ExposeNoQueryable()
    {
        AssertNone(
            from contract in Interfaces
            from method in contract.GetMethods()
            from type in method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType).SelectMany(WithArguments)
            where typeof(IQueryable).IsAssignableFrom(type)
            select $"{contract.FullName}.{method.Name} exposes {type}");
    }

    [Fact]
    public void Interfaces_ExposeNoErrorOfTheApiNorOperation()
    {
        AssertNone(
            from contract in Interfaces
            from method in contract.GetMethods()
            from type in method.GetParameters().Select(parameter => parameter.ParameterType).Append(method.ReturnType).SelectMany(WithArguments)
            where OnlyForOperations.Contains(NameOf(type))
            select $"{contract.FullName}.{method.Name} exposes {type}");
    }

    [Fact]
    public void Infrastructure_UsesNoOperationNorErrorOfTheApi()
    {
        AssertNone(
            from file in ProjectSource.Of("Infrastructure")
            from name in OnlyForOperations
            where file.Names.Contains(name)
            select $"{file.Path} uses {name}");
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

    private static string NameOf(Type type) => type.Name.Split('`')[0];

    private static Type? ImplementationOf(Type contract) => Infrastructure.GetTypes().SingleOrDefault(type =>
        type.IsClass && "I" + type.Name == contract.Name && contract.IsAssignableFrom(type));

    private static IEnumerable<Type> WithArguments(Type type) => type.HasElementType
        ? WithArguments(type.GetElementType()!)
        : type.GetGenericArguments().SelectMany(WithArguments).Append(type);

    /// <summary>What the <c>Add...</c> methods of Api and Infrastructure register, with the default options.</summary>
    private static ServiceCollection RegisteredServices()
    {
        var services = new ServiceCollection();
        var configuration = new ConfigurationBuilder().Build();
        var registrations = Api.GetTypes().Concat(Infrastructure.GetTypes())
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static))
            .Where(method => method.Name.StartsWith("Add", StringComparison.Ordinal)
                && method.GetParameters() is [{ ParameterType: var first }, ..] && first == typeof(IServiceCollection));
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
        Assert.True(found.Count == 0, "See ADR-022 and \"Backend architecture\" in CLAUDE.md:\n" + string.Join('\n', found));
    }
}
