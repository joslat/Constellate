using System.Reflection;
using Xunit;

namespace Constellate.Recorder.Ahp.Tests;

public sealed class AssemblyTests
{
    [Fact]
    public void ProjectAssemblyLoads()
    {
        var assembly = Assembly.Load("Constellate.Recorder.Ahp");
        Assert.Equal("Constellate.Recorder.Ahp", assembly.GetName().Name);
    }
}
