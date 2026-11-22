using FluentAssertions;
using GastroSpot.Shared.Models;

namespace GastroSpot.Tests.Unit.Security;

public sealed class LegalComplianceSettingsTests
{
    [Fact]
    public void DefaultSettings_ExposeProductionBlockers()
    {
        var settings = new LegalComplianceSettings();

        settings.GetProductionBlockers().Should().Contain(new[]
        {
            nameof(LegalComplianceSettings.CompanyName),
            nameof(LegalComplianceSettings.LegalContactEmail),
            nameof(LegalComplianceSettings.CustomerSupportEmail),
            nameof(LegalComplianceSettings.ComplaintEmail)
        });
        settings.RoleDescription.Should().Be("WYMAGA_DECYZJI_PRAWNEJ");
    }

    [Fact]
    public void CompleteBusinessProfile_HasNoProductionBlockers()
    {
        var settings = new LegalComplianceSettings
        {
            CompanyName = "GBCOM Sp. z o.o.",
            RegisteredAddress = "Adres 1",
            Krs = "0000000000",
            Nip = "0000000000",
            Regon = "000000000",
            LegalContactEmail = "legal@example.com",
            PrivacyContactEmail = "privacy@example.com",
            CustomerSupportEmail = "support@example.com",
            ComplaintEmail = "complaints@example.com",
            BusinessCorrespondenceAddress = "Adres 1"
        };

        settings.GetProductionBlockers().Should().BeEmpty();
    }
}
