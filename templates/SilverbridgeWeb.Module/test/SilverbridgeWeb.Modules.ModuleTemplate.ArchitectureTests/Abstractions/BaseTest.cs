using System.Reflection;
using SilverbridgeWeb.Modules.ModuleTemplate.Infrastructure;

namespace SilverbridgeWeb.Modules.ModuleTemplate.ArchitectureTests.Abstractions;

#pragma warning disable CA1515
public abstract class BaseTest
#pragma warning restore CA1515
{
    protected static readonly Assembly ApplicationAssembly = typeof(ModuleTemplate.Application.AssemblyReference).Assembly;

    protected static readonly Assembly DomainAssembly = typeof(ModuleTemplate.Domain.AssemblyReference).Assembly;

    protected static readonly Assembly InfrastructureAssembly = typeof(ModuleTemplateModule).Assembly;

    protected static readonly Assembly PresentationAssembly = typeof(ModuleTemplate.Presentation.AssemblyReference).Assembly;
}