using System.Reflection;
using Xunit;

namespace Constellate.Memory.Tests;

public sealed class AssemblyTests
{
    [Fact]
    public void ProjectAssemblyLoads()
    {
        var assembly = Assembly.Load("Constellate.Memory");
        Assert.Equal("Constellate.Memory", assembly.GetName().Name);
    }
}
