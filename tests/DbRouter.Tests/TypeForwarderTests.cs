using System.Reflection;
using Xunit;

namespace DbRouter.Tests;

public sealed class TypeForwarderTests
{
    [Fact]
    public void AggregateForwardsEveryPublicComponentType()
    {
        var aggregate = Assembly.Load("DbRouter");
        var components = new[] { "DbRouter.Core", "DbRouter.DependencyInjection", "DbRouter.EntityFrameworkCore" };
        var publicTypes = components.SelectMany(name => Assembly.Load(name).GetExportedTypes()).ToArray();

        Assert.NotEmpty(publicTypes);
        Assert.Equal(publicTypes.OrderBy(type => type.FullName),
            aggregate.GetForwardedTypes().OrderBy(type => type.FullName));
        foreach (var type in publicTypes)
        {
            Assert.Same(type, Type.GetType($"{type.FullName}, DbRouter", throwOnError: true));
        }
    }
}
