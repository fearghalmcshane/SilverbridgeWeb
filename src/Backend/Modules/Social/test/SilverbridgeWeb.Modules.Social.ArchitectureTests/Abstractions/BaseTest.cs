using System.Reflection;
using SilverbridgeWeb.Modules.Social.Infrastructure;

namespace SilverbridgeWeb.Modules.Social.ArchitectureTests.Abstractions;

#pragma warning disable CA1515
public abstract class BaseTest
#pragma warning restore CA1515
{
    protected static readonly Assembly ApplicationAssembly = typeof(Social.Application.AssemblyReference).Assembly;

    protected static readonly Assembly DomainAssembly = typeof(Social.Domain.AssemblyReference).Assembly;

    protected static readonly Assembly InfrastructureAssembly = typeof(SocialModule).Assembly;

    protected static readonly Assembly PresentationAssembly = typeof(Social.Presentation.AssemblyReference).Assembly;
}