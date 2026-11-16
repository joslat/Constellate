using System.Reflection;
using Xunit;

namespace Constellate.Recorder.Hooks.Tests;

public sealed class AssemblyTests
{
    [Fact]
    public void ProjectAssemblyLoads()
    {
        var assembly = Assembly.Load("Constellate.Recorder.Hooks");
        Assert.Equal("Constellate.Recorder.Hooks", assembly.GetName().Name);
    }
}
