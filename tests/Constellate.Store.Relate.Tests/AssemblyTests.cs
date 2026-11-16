using System.Reflection;
using Xunit;

namespace Constellate.Store.Relate.Tests;

public sealed class AssemblyTests
{
    [Fact]
    public void ProjectAssemblyLoads()
    {
        var assembly = Assembly.Load("Constellate.Store.Relate");
        Assert.Equal("Constellate.Store.Relate", assembly.GetName().Name);
    }
}
