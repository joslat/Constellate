using System.Reflection;
using Xunit;

namespace Constellate.Mind.Host.Tests;

public sealed class AssemblyTests
{
    [Fact]
    public void ProjectAssemblyLoads()
    {
        var assembly = Assembly.Load("Constellate.Mind.Host");
        Assert.Equal("Constellate.Mind.Host", assembly.GetName().Name);
    }
}
