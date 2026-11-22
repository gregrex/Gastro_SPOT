using GastroSpot.Web.Security;

namespace GastroSpot.Tests.Unit.Security;

public sealed class ProductionHostPolicyTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("*")]
    [InlineData("example.com, *")]
    public void Validate_RejectsMissingOrWildcardHostList(string? allowedHosts)
    {
        var act = () => ProductionHostPolicy.Validate(allowedHosts);

        Assert.Throws<InvalidOperationException>(act);
    }

    [Theory]
    [InlineData("example.com")]
    [InlineData("example.com, admin.example.com")]
    [InlineData("*.example.com")]
    public void Validate_AcceptsExplicitHostPatterns(string allowedHosts)
    {
        ProductionHostPolicy.Validate(allowedHosts);
    }
}
