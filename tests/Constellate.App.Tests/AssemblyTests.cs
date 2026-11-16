using System.Reflection;
using Xunit;

namespace Constellate.App.Tests;

public sealed class AssemblyTests
{
    [Fact]
    public void ProjectAssemblyLoads()
    {
        var assembly = Assembly.Load("Constellate.App");
        Assert.Equal("Constellate.App", assembly.GetName().Name);
    }
}
