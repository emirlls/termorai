using Termorai.Enums;

namespace Termorai.Models.Extraction;

/// <param name="Key">Stable key stored with every extracted value and used as the localization key suffix.</param>
/// <param name="Description">English instruction for the model: what the field means and how to normalize it.</param>
public sealed record ContractFieldDefinition(string Key, FieldValueType ValueType, string Description);
