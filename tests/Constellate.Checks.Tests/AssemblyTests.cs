using System.Reflection;
using Xunit;

namespace Constellate.Checks.Tests;

public sealed class AssemblyTests
{
    [Fact]
    public void ProjectAssemblyLoads()
    {
        var assembly = Assembly.Load("Constellate.Checks");
        Assert.Equal("Constellate.Checks", assembly.GetName().Name);
    }
}
