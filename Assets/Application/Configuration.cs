using System.Collections.Generic;

namespace PawnStories.Application
{
    public interface IPackageSelection
    {
        string PackageId { get; }
        string ReleaseVersion { get; }
        string VariantId { get; }
    }

    public interface IExtensionOverride
    {
        string OwnerId { get; }
        string ExtensionName { get; }
        string ProviderId { get; }
    }

    public interface ISimulationConfiguration
    {
        int Seed { get; }
        IPackageSelection World { get; }
        IPackageSelection Player { get; }

        // Activation order; slot overrides express a specific provider choice.
        IReadOnlyList<IPackageSelection> AdditionalPackages { get; }
        IReadOnlyList<IExtensionOverride> ExtensionOverrides { get; }
    }
}
