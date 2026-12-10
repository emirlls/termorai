using System.Collections.Generic;
using System.Linq;
using Termorai.Enums;
using Termorai.Models.Extraction;

namespace Termorai.Extraction;

/// <summary>
/// The versioned schema of contract fields. The schema version is stored with every extracted value; a change of
/// keys, types or descriptions needs a new version so earlier extractions stay explainable.
/// </summary>
public static class ContractFieldCatalog
{
    public const string SchemaVersion = "contract-fields-v1";

    public static class Keys
    {
        public const string ContractTitle = nameof(ContractTitle);
        public const string ContractType = nameof(ContractType);
        public const string Parties = nameof(Parties);
        public const string EffectiveDate = nameof(EffectiveDate);
        public const string StartDate = nameof(StartDate);
        public const string EndDate = nameof(EndDate);
        public const string RenewalTerms = nameof(RenewalTerms);
        public const string AutoRenewal = nameof(AutoRenewal);
        public const string NoticePeriodDays = nameof(NoticePeriodDays);
        public const string TerminationTerms = nameof(TerminationTerms);
        public const string PaymentTerms = nameof(PaymentTerms);
        public const string PaymentDays = nameof(PaymentDays);
        public const string PriceAdjustment = nameof(PriceAdjustment);
        public const string Penalties = nameof(Penalties);
        public const string LiabilityCap = nameof(LiabilityCap);
        public const string Indemnity = nameof(Indemnity);
        public const string Confidentiality = nameof(Confidentiality);
        public const string DataProtection = nameof(DataProtection);
        public const string IntellectualProperty = nameof(IntellectualProperty);
        public const string GoverningLaw = nameof(GoverningLaw);
        public const string Jurisdiction = nameof(Jurisdiction);
        public const string Assignment = nameof(Assignment);
        public const string ForceMajeure = nameof(ForceMajeure);
        public const string DisputeResolution = nameof(DisputeResolution);
        public const string Currency = nameof(Currency);
        public const string ContractValue = nameof(ContractValue);
    }

    public static IReadOnlyList<ContractFieldDefinition> Fields { get; } =
    [
        new(Keys.ContractTitle, FieldValueType.Text, "Title of the contract as written in the document."),
        new(Keys.ContractType, FieldValueType.Text, "Kind of contract, e.g. supply, service, employment, non-disclosure, lease, sales."),
        new(Keys.Parties, FieldValueType.PartyList, "Contracting parties with their role, formatted 'Name (Role); Name (Role)'."),
        new(Keys.EffectiveDate, FieldValueType.Date, "Date the contract takes effect or is signed, as yyyy-MM-dd."),
        new(Keys.StartDate, FieldValueType.Date, "Start date of the contract term, as yyyy-MM-dd."),
        new(Keys.EndDate, FieldValueType.Date, "End or expiry date of the contract term, as yyyy-MM-dd. Do not compute it if it is not written."),
        new(Keys.RenewalTerms, FieldValueType.Text, "How and when the contract renews, in one sentence."),
        new(Keys.AutoRenewal, FieldValueType.Boolean, "true when the contract renews automatically unless notice is given, false when it does not."),
        new(Keys.NoticePeriodDays, FieldValueType.Duration, "Notice period for termination or non-renewal in whole days (1 month = 30 days)."),
        new(Keys.TerminationTerms, FieldValueType.Text, "Conditions under which a party may terminate, in one or two sentences."),
        new(Keys.PaymentTerms, FieldValueType.Text, "Payment conditions in one sentence."),
        new(Keys.PaymentDays, FieldValueType.Duration, "Days allowed for payment after invoice or delivery, in whole days."),
        new(Keys.PriceAdjustment, FieldValueType.Text, "Whether and how prices may change, and who may change them."),
        new(Keys.Penalties, FieldValueType.Text, "Contractual penalties, liquidated damages or termination fees."),
        new(Keys.LiabilityCap, FieldValueType.Text, "Limit of liability, or 'unlimited' when the text says liability is unlimited."),
        new(Keys.Indemnity, FieldValueType.Text, "Indemnification obligations in one sentence."),
        new(Keys.Confidentiality, FieldValueType.Text, "Confidentiality obligations and their duration."),
        new(Keys.DataProtection, FieldValueType.Text, "Personal data protection obligations (KVKK, GDPR) in one sentence."),
        new(Keys.IntellectualProperty, FieldValueType.Text, "Ownership and licensing of intellectual property."),
        new(Keys.GoverningLaw, FieldValueType.Text, "Law that governs the contract."),
        new(Keys.Jurisdiction, FieldValueType.Text, "Courts or enforcement offices that have jurisdiction."),
        new(Keys.Assignment, FieldValueType.Text, "Whether the contract may be assigned or transferred."),
        new(Keys.ForceMajeure, FieldValueType.Text, "Force majeure provisions in one sentence."),
        new(Keys.DisputeResolution, FieldValueType.Text, "How disputes are resolved (courts, arbitration, mediation)."),
        new(Keys.Currency, FieldValueType.Currency, "ISO 4217 code of the contract currency, e.g. TRY, EUR, USD."),
        new(Keys.ContractValue, FieldValueType.Money, "Total contract value as a number with a dot decimal separator, without currency.")
    ];

    private static readonly Dictionary<string, ContractFieldDefinition> ByKey = Fields.ToDictionary(field => field.Key);

    public static ContractFieldDefinition? Find(string key) => ByKey.GetValueOrDefault(key);
}
