using System;
using System.Collections.Generic;
using PawnStories.Application;
using PawnStories.Simulation;

namespace PawnStories.Bootstrap
{
    public enum PackageRole
    {
        World,
        Player,
        Module,
        Mod
    }

    [Flags]
    public enum ModKind
    {
        None = 0,
        Additive = 1,
        Replacement = 2,
        Modifier = 4,
        Integration = 8
    }

    public interface IPackageSpecification
    {
        string Id { get; }
        string ReleaseVersion { get; }
        PackageRole Role { get; }
        ModKind ModKinds { get; }
        IReadOnlyList<string> VariantIds { get; }
        IReadOnlyList<string> RequiredPackageIds { get; }
    }

    public interface IPackageCatalog
    {
        bool TryDescribe(IPackageSelection selection, out IPackageSpecification specification);
        ISimulationPackage Create(IPackageSelection selection);
    }
}
