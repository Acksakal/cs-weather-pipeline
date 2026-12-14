using WeatherPipeline.Core.Models;

namespace WeatherPipeline.Tests;

public sealed class ArchitectureTests
{
    [Fact]
    public void Core_DoesNotUseTheConsole() // NFR-1
    {
        // The compiler records only the assemblies that the code really uses.
        var used = typeof(Reading).Assembly.GetReferencedAssemblies().Select(assembly => assembly.Name);

        Assert.DoesNotContain("System.Console", used);
    }
}
