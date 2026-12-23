using System.Linq;
using Content.Shared._WL.Languages;
using Content.Shared._WL.Records;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Roles;
using Content.Shared.StationRecords;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;

namespace Content.Client._WL.Records;

public static class RecordIdentityBuilder
{
    public static RecordIdentityData FromStationRecord(
        GeneralStationRecord record,
        IPrototypeManager prototypes,
        Func<string, string> loc)
    {
        var noData = loc("records-value-no-data");
        // Starlight - Start
        // A custom species name is stored as plain text, not as a prototype ID, so it takes priority here.
        var species = !string.IsNullOrWhiteSpace(record.CustomSpeciesName)
            ? record.CustomSpeciesName
            : prototypes.TryIndex<SpeciesPrototype>(record.Species, out var speciesPrototype)
                ? loc(speciesPrototype.Name)
                : noData;
        // Starlight - End
        var confederation = prototypes.TryIndex<ConfederationRecordsPrototype>(record.Confederation, out var confederationPrototype)
            ? loc(confederationPrototype.Name)
            : noData;
        var brainSource = prototypes.TryIndex<BrainSourcePrototype>(record.BrainSource, out var brainSourcePrototype)
            ? loc(brainSourcePrototype.Name)
            : noData;
        var languages = record.Languages
            .Select(id => prototypes.TryIndex(id, out var language) ? loc(language.Name) : id.Id)
            .ToList();

        // Wormix-Edit-Start
        var specializations = string.Empty;
        if (record.MainSpecialization != null || record.AdditionalSpecialization != null)
        {
            string SpecName(string? id)
            {
                if (id == null) return string.Empty;
                return prototypes.TryIndex<SpecializationPrototype>(id, out var spec)
                    ? Loc.GetString(spec.Name)
                    : id;
            }

            var parts = new List<string>();
            if (record.MainSpecialization != null)
                parts.Add(Loc.GetString("records-spec-main", ("spec", SpecName(record.MainSpecialization))));
            if (record.AdditionalSpecialization != null)
                parts.Add(Loc.GetString("records-spec-additional", ("spec", SpecName(record.AdditionalSpecialization))));
            specializations = string.Join(", ", parts);
        }
        // Wormix-Edit-End

        return new RecordIdentityData(
            record.Name,
            record.JobTitle,
            record.Fingerprint ?? noData,
            record.DNA ?? noData,
            string.IsNullOrWhiteSpace(record.Fullname) ? record.Name : record.Fullname,
            loc(record.Species is "Ipc" or "Android"
                ? "records-date-of-manufacture-edit"
                : "records-date-of-birth-edit"),
            string.IsNullOrWhiteSpace(record.DateOfBirth) ? noData : record.DateOfBirth,
            loc($"humanoid-profile-editor-sex-{record.Sex.ToString().ToLowerInvariant()}-text"),
            species,
            $"{record.Height} {loc("records-height-unit-centimeters")}",
            languages.Count == 0 ? noData : string.Join(", ", languages),
            confederation,
            brainSource,
            string.IsNullOrWhiteSpace(record.Country) ? noData : record.Country,
            specializations); // Wormix
    }
}
