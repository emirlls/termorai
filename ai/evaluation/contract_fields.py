"""The contract field schema the API sends (ContractFieldCatalog, schema version contract-fields-v1).

A copy for evaluation only: the API owns the schema and sends it with every request. Keep it in step with
src/Termorai.Domain/Extraction/ContractFieldCatalog.cs when the schema version changes.
"""

from app.contract_schemas import FieldSpec

SCHEMA_VERSION = "contract-fields-v1"

FIELDS = [
    FieldSpec(key=key, type=type_, description=description)
    for key, type_, description in [
        ("ContractTitle", "Text", "Title of the contract as written in the document."),
        ("ContractType", "Text", "Kind of contract, e.g. supply, service, employment, non-disclosure, lease, sales."),
        ("Parties", "PartyList", "Contracting parties with their role, formatted 'Name (Role); Name (Role)'."),
        ("EffectiveDate", "Date", "Date the contract takes effect or is signed, as yyyy-MM-dd."),
        ("StartDate", "Date", "Start date of the contract term, as yyyy-MM-dd."),
        ("EndDate", "Date", "End or expiry date of the contract term, as yyyy-MM-dd. Do not compute it if it is not written."),
        ("RenewalTerms", "Text", "How and when the contract renews, in one sentence."),
        ("AutoRenewal", "Boolean", "true when the contract renews automatically unless notice is given, false when it does not."),
        ("NoticePeriodDays", "Duration", "Notice period for termination or non-renewal in whole days (1 month = 30 days)."),
        ("TerminationTerms", "Text", "Conditions under which a party may terminate, in one or two sentences."),
        ("PaymentTerms", "Text", "Payment conditions in one sentence."),
        ("PaymentDays", "Duration", "Days allowed for payment after invoice or delivery, in whole days."),
        ("PriceAdjustment", "Text", "Whether and how prices may change, and who may change them."),
        ("Penalties", "Text", "Contractual penalties, liquidated damages or termination fees."),
        ("LiabilityCap", "Text", "Limit of liability, or 'unlimited' when the text says liability is unlimited."),
        ("Indemnity", "Text", "Indemnification obligations in one sentence."),
        ("Confidentiality", "Text", "Confidentiality obligations and their duration."),
        ("DataProtection", "Text", "Personal data protection obligations (KVKK, GDPR) in one sentence."),
        ("IntellectualProperty", "Text", "Ownership and licensing of intellectual property."),
        ("GoverningLaw", "Text", "Law that governs the contract."),
        ("Jurisdiction", "Text", "Courts or enforcement offices that have jurisdiction."),
        ("Assignment", "Text", "Whether the contract may be assigned or transferred."),
        ("ForceMajeure", "Text", "Force majeure provisions in one sentence."),
        ("DisputeResolution", "Text", "How disputes are resolved (courts, arbitration, mediation)."),
        ("Currency", "Currency", "ISO 4217 code of the contract currency, e.g. TRY, EUR, USD."),
        ("ContractValue", "Money", "Total contract value as a number with a dot decimal separator, without currency."),
    ]
]
