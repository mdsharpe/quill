using System.Reflection;

namespace Quill.Application.Tests;

public sealed class SolutionSmokeTests
{
    [Fact]
    public void ApplicationProjectReferenceCanBeLoaded()
    {
        var assembly = Assembly.Load(new AssemblyName("Quill.Application"));

        Assert.Equal("Quill.Application", assembly.GetName().Name);
    }
}
