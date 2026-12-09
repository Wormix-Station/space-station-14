using System.Numerics;
using Content.Shared.Chat.Prototypes;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.Preferences;
using Content.Shared._WL.CharacterInformation; // Wormix-ERPStatus
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Content.Shared.Traits;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Shared.Humanoid;

/// <summary>
/// Holds all of the data for importing / exporting character profiles.
/// </summary>
[DataDefinition]
public sealed partial class HumanoidProfileExportV1
{
    [DataField]
    public string ForkId;

    [DataField]
    public int Version = 1;

    [DataField(required: true)]
    public HumanoidCharacterProfileV1 Profile = default!;

    public HumanoidProfileExportV2 ToV2()
    {
        return new()
        {
            ForkId = ForkId,
            Version = 2,
            Profile = Profile.ToV2()
        };
    }
}

[DataDefinition, Serializable]
public sealed partial class HumanoidCharacterProfileV1
{
    [DataField("_jobPriorities")]
    public Dictionary<ProtoId<JobPrototype>, JobPriority> JobPriorities = new();

    [DataField("_antagPreferences")]
    public HashSet<ProtoId<AntagPrototype>> AntagPreferences = new();

    [DataField("_traitPreferences")]
    public HashSet<ProtoId<TraitPrototype>> TraitPreferences = new();

    [DataField("_loadouts")]
    public Dictionary<string, RoleLoadout> Loadouts = new();

    [DataField("_jobSubnames")]
    public Dictionary<string, string> JobSubnames = new();

    [DataField("_jobUnblockings")]
    public Dictionary<string, bool> JobUnblockings = new();

    [DataField]
    public string Name;

    [DataField]
    public string FlavorText;

    [DataField]
    public string OocText; //WL-Changes: OOC text

    // Orion-Edit-Start: Wormix-Goob imports - Goobstation forks export these under different names.
    [DataField("oocFlavorText")]
    public string? GoobOocText;

    [DataField("customSpecies")]
    public string? GoobCustomSpecies;

    [DataField("voice")]
    public string? GoobVoice;
    // Orion-Edit-End

    [DataField]
    public EnumERPStatus ERPStatus; // Wormix-ERPStatus

    [DataField]
    public ProtoId<SpeciesPrototype> Species;

    // Starlight
    [DataField]
    public string CustomSpeciesName = "";

    [DataField] //Corvax-TTS
    public string TTSVoice = HumanoidProfileSystem.DefaultVoice;

    [DataField]
    public int Age;

    [DataField]
    public float Height; //WL-Changes: Height. EE edit - height: legacy WL files store cm (130-200), Goobstation/Wormix-Station-14 files store a multiplier

    // EE edit - height
    [DataField]
    public float Width = 1f;

    [DataField]
    public Sex Sex;

    [DataField]
    public Gender Gender;

    [DataField]
    public HumanoidCharacterAppearanceV1 Appearance;

    [DataField]
    public SpawnPriorityPreference SpawnPriority;

    [DataField]
    public PreferenceUnavailableMode PreferenceUnavailable;

    //WL-Changes: Records start
    [DataField]
    public string MedicalRecord;

    [DataField]
    public string SecurityRecord;

    [DataField]
    public string EmploymentRecord;

    [DataField]
    public string FullName;

    [DataField]
    public string DateOfBirth;

    [DataField]
    public string Confederation;

    [DataField]
    public string BrainSource;

    [DataField]
    public string Country;

    [DataField("skills")]
    public Dictionary<string, Dictionary<byte, int>> Skills = new();

    //WL-Changes: Records end
    public HumanoidCharacterProfile ToV2()
    {
        // EE edit - height: legacy cm -> multiplier
        var height = Height > 10f ? Height / HumanoidCharacterProfile.LegacyHeightBase : Height;
        // Orion-Edit-Start: Wormix-Goob imports - fall back to Goob field names when the WL ones are absent.
        var oocText = OocText ?? GoobOocText ?? "";
        var customSpecies = string.IsNullOrEmpty(CustomSpeciesName) ? (GoobCustomSpecies ?? "") : CustomSpeciesName;
        var ttsVoice = GoobVoice ?? TTSVoice;
        // Orion-Edit-End
        return new HumanoidCharacterProfile(Name, FlavorText, oocText, ERPStatus, Species, customSpecies, ttsVoice, Age, height, Sex, GetDefaultVoice(Species, Sex), Gender, Appearance.ToV2(Species), SpawnPriority, JobPriorities, PreferenceUnavailable, JobSubnames, AntagPreferences, TraitPreferences, new Dictionary<ProtoId<TraitPrototype>, int>(), Loadouts, JobUnblockings, MedicalRecord, SecurityRecord, EmploymentRecord, FullName, DateOfBirth, Confederation, BrainSource, Country, Skills).WithWidth(Width); //Wormix-Changes; Wormix fiches
    }

    // In V2 voices are stored as a separate database entry, this picks the default for the species and sex, which would give the same voice as pre-nubody.
    private ProtoId<EmoteSoundsPrototype> GetDefaultVoice(ProtoId<SpeciesPrototype> species, Sex sex)
    {
        var prototypeManager = IoCManager.Resolve<IPrototypeManager>();

        var speciesPrototye = prototypeManager.Index(species);
        return speciesPrototye.DefaultSoundsBySex[(int)sex];
    }
}


[DataDefinition, Serializable]
public sealed partial class HumanoidCharacterAppearanceV1
{
    [DataField("hair")]
    public string HairStyleId;

    [DataField]
    public Color HairColor;

    [DataField("facialHair")]
    public string FacialHairStyleId;

    [DataField]
    public Color FacialHairColor;

    [DataField]
    public Color EyeColor;

    [DataField]
    public Color SkinColor;

    [DataField]
    public List<Marking> Markings = new();

    public HumanoidCharacterAppearance ToV2(ProtoId<SpeciesPrototype> species)
    {
        var markingManager = IoCManager.Resolve<MarkingManager>();

        var incomingMarkings = Markings.ShallowClone();
        if (HairStyleId != string.Empty)
            incomingMarkings.Add(new(HairStyleId, new List<Color>() { HairColor }));
        if (FacialHairStyleId != string.Empty)
            incomingMarkings.Add(new(FacialHairStyleId, new List<Color>() { FacialHairColor }));

        return new HumanoidCharacterAppearance(EyeColor, SkinColor, markingManager.ConvertMarkings(incomingMarkings, species));
    }
}
