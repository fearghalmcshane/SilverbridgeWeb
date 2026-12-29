using System.Reflection;
using SilverbridgeWeb.Modules.Coaching.Infrastructure;

namespace SilverbridgeWeb.Modules.Coaching.ArchitectureTests.Abstractions;

#pragma warning disable CA1515
public abstract class BaseTest
#pragma warning restore CA1515
{
    protected static readonly Assembly ApplicationAssembly = typeof(Coaching.Application.AssemblyReference).Assembly;

    protected static readonly Assembly DomainAssembly = typeof(Coaching.Domain.AssemblyReference).Assembly;

    protected static readonly Assembly InfrastructureAssembly = typeof(CoachingModule).Assembly;

    protected static readonly Assembly PresentationAssembly = typeof(Coaching.Presentation.AssemblyReference).Assembly;
}