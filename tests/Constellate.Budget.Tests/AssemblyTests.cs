using System.Reflection;
using Xunit;

namespace Constellate.Budget.Tests;

public sealed class AssemblyTests
{
    [Fact]
    public void ProjectAssemblyLoads()
    {
        var assembly = Assembly.Load("Constellate.Budget");
        Assert.Equal("Constellate.Budget", assembly.GetName().Name);
    }
}
