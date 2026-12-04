using System.Text.Json;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class ClaudeHookHelperTests
{
    [Fact]
    public void TheStagedSelfContainedHelperUsesTheInstalledRuntime()
    {
        var published = """
            {"runtimeOptions":{"tfm":"net10.0",
                "includedFrameworks":[{"name":"Microsoft.NETCore.App","version":"10.0.14"}],
                "configProperties":{"System.Reflection.Metadata.MetadataUpdater.IsSupported":false}}}
            """u8.ToArray();

        using var config = JsonDocument.Parse(ClaudeHookHelper.FrameworkDependentConfig(published));
        var options = config.RootElement.GetProperty("runtimeOptions");
        Assert.False(options.TryGetProperty("includedFrameworks", out _));
        var framework = options.GetProperty("framework");
        Assert.Equal("Microsoft.NETCore.App", framework.GetProperty("name").GetString());
        Assert.Equal("10.0.0", framework.GetProperty("version").GetString());
        Assert.False(options.GetProperty("configProperties")
            .GetProperty("System.Reflection.Metadata.MetadataUpdater.IsSupported").GetBoolean());
    }

    [Fact]
    public void AnAlreadyFrameworkDependentHelperKeepsTheOriginalBytes()
    {
        var frameworkDependent = """
            {"runtimeOptions":{"tfm":"net10.0","framework":{"name":"Microsoft.NETCore.App","version":"10.0.0"}}}
            """u8.ToArray();

        Assert.Same(frameworkDependent, ClaudeHookHelper.FrameworkDependentConfig(frameworkDependent));
    }

    [Fact]
    public void TheStagedDependencyManifestKeepsManagedProjectsAndOmitsTheBundledRuntimePack()
    {
        const string packName = "runtimepack.Microsoft.NETCore.App.Runtime.win-x64";
        const string pack = packName + "/10.0.14";
        const string runtimeTarget = ".NETCoreApp,Version=v10.0/win-x64";
        var published = """
            {"runtimeTarget":{"name":"@TARGET@"},
             "targets":{"@TARGET@":{"Hooks/1.0.0":{"dependencies":{
                "Constellate.Contracts":"1.0.0","@PACK_NAME@":"10.0.14"}},
                "@PACK@":{"native":{"coreclr.dll":{}}},
                "Constellate.Contracts/1.0.0":{"runtime":{"Constellate.Contracts.dll":{}}}}},
             "libraries":{"Hooks/1.0.0":{"type":"project"},"@PACK@":{"type":"runtimepack"},
                "Constellate.Contracts/1.0.0":{"type":"project"}}}
            """.Replace("@TARGET@", runtimeTarget, StringComparison.Ordinal)
                .Replace("@PACK_NAME@", packName, StringComparison.Ordinal)
                .Replace("@PACK@", pack, StringComparison.Ordinal);

        using var manifest = JsonDocument.Parse(ClaudeHookHelper.OmitBundledRuntimeDependencies(
            System.Text.Encoding.UTF8.GetBytes(published)));
        var target = manifest.RootElement.GetProperty("targets").GetProperty(runtimeTarget);
        Assert.False(target.TryGetProperty(pack, out _));
        Assert.False(manifest.RootElement.GetProperty("libraries").TryGetProperty(pack, out _));
        var references = target.GetProperty("Hooks/1.0.0").GetProperty("dependencies");
        Assert.False(references.TryGetProperty(packName, out _));
        Assert.Equal("1.0.0", references.GetProperty("Constellate.Contracts").GetString());
        Assert.True(target.GetProperty("Constellate.Contracts/1.0.0").GetProperty("runtime")
            .TryGetProperty("Constellate.Contracts.dll", out _));
    }
}
