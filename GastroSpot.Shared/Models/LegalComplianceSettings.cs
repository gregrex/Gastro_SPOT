namespace GastroSpot.Shared.Models;

/// <summary>
/// Centralny, konfigurowalny profil prawny usługi. Dane kontaktowe są celowo
/// konfigurowane poza kodem, aby nie publikować niezweryfikowanych wartości.
/// </summary>
public sealed class LegalComplianceSettings
{
    public string CompanyName { get; set; } = "";
    public string RegisteredAddress { get; set; } = "";
    public string Krs { get; set; } = "";
    public string Nip { get; set; } = "";
    public string Regon { get; set; } = "";
    public string ShareCapital { get; set; } = "";
    public string LegalContactEmail { get; set; } = "";
    public string PrivacyContactEmail { get; set; } = "";
    public string CustomerSupportEmail { get; set; } = "";
    public string ComplaintEmail { get; set; } = "";
    public string SubscriptionCancellationEmail { get; set; } = "";
    public string DsaContactEmail { get; set; } = "";
    public string AccessibilityContactEmail { get; set; } = "";
    public string CustomerSupportPhone { get; set; } = "";
    public string BusinessCorrespondenceAddress { get; set; } = "";

    public string RoleDescription { get; set; } = "WYMAGA_DECYZJI_PRAWNEJ";
    public bool HasDataProtectionOfficer { get; set; }
    public bool IsConsumerService { get; set; }
    public bool AllowsMinors { get; set; }
    public bool UsesArtificialIntelligence { get; set; }
    public bool AllowsUserGeneratedContent { get; set; }
    public bool UsesAdvertising { get; set; }
    public bool UsesRewardedAdvertising { get; set; }
    public bool UsesSubscriptions { get; set; }
    public bool UsesAutomatedRenewal { get; set; }
    public bool UsesMarketingCommunication { get; set; }
    public bool UsesProfiling { get; set; }
    public bool UsesPersonalizedPricing { get; set; }
    public bool TransfersDataOutsideEea { get; set; }
    public bool AccessibilityActApplicable { get; set; }

    public string PrivacyPolicyVersion { get; set; } = "draft-2026-08-24";
    public string TermsVersion { get; set; } = "draft-2026-08-24";
    public string CookiesPolicyVersion { get; set; } = "draft-2026-08-24";

    public IReadOnlyList<string> GetProductionBlockers()
    {
        var required = new (string Name, string Value)[]
        {
            (nameof(CompanyName), CompanyName),
            (nameof(RegisteredAddress), RegisteredAddress),
            (nameof(Krs), Krs),
            (nameof(Nip), Nip),
            (nameof(Regon), Regon),
            (nameof(LegalContactEmail), LegalContactEmail),
            (nameof(PrivacyContactEmail), PrivacyContactEmail),
            (nameof(CustomerSupportEmail), CustomerSupportEmail),
            (nameof(ComplaintEmail), ComplaintEmail),
            (nameof(BusinessCorrespondenceAddress), BusinessCorrespondenceAddress)
        };

        return required
            .Where(item => string.IsNullOrWhiteSpace(item.Value))
            .Select(item => item.Name)
            .ToArray();
    }
}
