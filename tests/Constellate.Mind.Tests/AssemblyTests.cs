using System.Reflection;
using Xunit;

namespace Constellate.Mind.Tests;

public sealed class AssemblyTests
{
    [Fact]
    public void ProjectAssemblyLoads()
    {
        var assembly = Assembly.Load("Constellate.Mind");
        Assert.Equal("Constellate.Mind", assembly.GetName().Name);
    }
}
