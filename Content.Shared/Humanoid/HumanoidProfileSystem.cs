using System.Numerics;
using Content.Shared.Corvax.TTS;
using Content.Shared._EinsteinEngines.HeightAdjust; // EE edit - height
using Content.Shared._WL.Barks; // WL-Changes
using Content.Shared.Examine;
using Content.Shared.Humanoid.Prototypes;
using Content.Shared.IdentityManagement;
using Content.Shared.Preferences;
using Content.Shared.Sprite;
using Robust.Shared.Enums;
using Robust.Shared.GameObjects.Components.Localization;
using Robust.Shared.Prototypes;

namespace Content.Shared.Humanoid;

public sealed partial class HumanoidProfileSystem : EntitySystem
{
    [Dependency] private GrammarSystem _grammar = default!;
    [Dependency] private SharedScaleVisualsSystem _scale = default!; // WL-Changes
    [Dependency] private HeightAdjustSystem _heightAdjust = default!; // EE edit - height

    // Corvax-TTS-Start
    public const string DefaultVoice = "Garithos";
    public static readonly Dictionary<Sex, string> DefaultSexVoice = new()
    {
        {Sex.Male, "Garithos"},
        {Sex.Female, "Maiev"},
        {Sex.Unsexed, "Myron"},
    };
    // Corvax-TTS-End

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HumanoidProfileComponent, ExaminedEvent>(OnExamined);
    }

    // Wormix-Edit-Start: ADT xenobiology port (gender change potion)
    public void SetGender(Entity<HumanoidProfileComponent?> ent, Gender newGender)
    {
        if (!Resolve(ent, ref ent.Comp))
            return;

        if (ent.Comp.Gender == newGender)
            return;

        ent.Comp.Gender = newGender;
        Dirty(ent);
    }
    // Wormix-Edit-End

    public void ApplyProfileTo(Entity<HumanoidProfileComponent?> ent, HumanoidCharacterProfile profile)
    {
        if (!Resolve(ent, ref ent.Comp))
            return;

        ent.Comp.Gender = profile.Gender;
        ent.Comp.Age = profile.Age;
        ent.Comp.Species = profile.Species;
        ent.Comp.Voice = profile.Voice;
        ent.Comp.Sex = profile.Sex;
        ent.Comp.CustomSpecieName = profile.CustomSpeciesName; // Starlight


        // Corvax-TTS-start
        ent.Comp.TTSVoice = profile.TTSVoice;
        if (TryComp<TTSComponent>(ent, out var _TTSComponent) && _TTSComponent.VoicePrototypeId == "Taskmaster")
        {
            _TTSComponent.VoicePrototypeId = profile.TTSVoice;
        }
        // WL-Changes-Start: Speech barks
        if (TryComp<SpeechBarksComponent>(ent, out var barks))
        {
            barks.Voice = profile.BarkVoice;
            barks.Pitch = profile.BarkPitch;
            barks.MinDelay = profile.BarkMinDelay;
            barks.MaxDelay = profile.BarkMaxDelay;
            Dirty(ent.Owner, barks);
        }
        ent.Comp.BrainSource = profile.BrainSource;
        // WL-Changes-End
        // Corvax-TTS-end
        // EE edit - height-Start
        // Goobstation: port EE height/width sliders
        ent.Comp.Height = profile.Height;
        ent.Comp.Width = profile.Width;
        ApplyScale(ent);
        // EE edit - height-End
        Dirty(ent);

        var voiceChanged = new VoiceChangedEvent(ent.Comp.Voice, profile.Voice);
        RaiseLocalEvent(ent, ref voiceChanged);

        if (TryComp<GrammarComponent>(ent, out var grammar))
        {
            _grammar.SetGender((ent, grammar), profile.Gender);
        }
    }

    // EE edit - height-Start
    public void ApplyScale(Entity<HumanoidProfileComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp) || !ProtoMan.TryIndex(ent.Comp.Species, out var species))
            return;

        ent.Comp.Height = Math.Clamp(ent.Comp.Height, species.MinHeightScale, species.MaxHeightScale);
        ent.Comp.Width = Math.Clamp(ent.Comp.Width, species.MinWidthScale, species.MaxWidthScale);
        _scale.SetSpriteScale(ent, new Vector2(ent.Comp.Width, ent.Comp.Height));
        _heightAdjust.SetScale(ent, new Vector2(ent.Comp.Width, ent.Comp.Height));
        Dirty(ent);
    }

    public void SetHeight(Entity<HumanoidProfileComponent?> ent, float height)
    {
        if (!Resolve(ent, ref ent.Comp))
            return;

        ent.Comp.Height = height;
        ApplyScale(ent);
    }

    /// <summary>
    ///     Admin API: sets height in centimeters, consistent with the profile editor labels.
    /// </summary>
    public void SetHeightCm(Entity<HumanoidProfileComponent?> ent, float cm)
    {
        if (!Resolve(ent, ref ent.Comp) || !ProtoMan.TryIndex(ent.Comp.Species, out var species))
            return;

        SetHeight(ent, cm / species.AverageHeight);
    }

    public void SetWidth(Entity<HumanoidProfileComponent?> ent, float width)
    {
        if (!Resolve(ent, ref ent.Comp))
            return;

        ent.Comp.Width = width;
        ApplyScale(ent);
    }

    /// <summary>
    ///     Admin API: sets width in centimeters, consistent with the profile editor labels.
    /// </summary>
    public void SetWidthCm(Entity<HumanoidProfileComponent?> ent, float cm)
    {
        if (!Resolve(ent, ref ent.Comp) || !ProtoMan.TryIndex(ent.Comp.Species, out var species))
            return;

        SetWidth(ent, cm / species.AverageWidth);
    }
    // EE edit - height-End

    private void OnExamined(Entity<HumanoidProfileComponent> ent, ref ExaminedEvent args)
    {
        if (!ent.Comp.Examinable)
            return;

        var identity = Identity.Entity(ent, EntityManager);
        var species = GetSpeciesRepresentation(ent.Comp.Species, ent.Comp.CustomSpecieName).ToLower(); // Starlight edit
        var age = GetAgeRepresentation(ent.Comp.Species, ent.Comp.Age);
        // EE edit - height-Start
        // Goobstation: port EE height/width sliders
        var height = ProtoMan.TryIndex(ent.Comp.Species, out var speciesProto)
            ? GetHeightRepresentation((int) MathF.Round(speciesProto.AverageHeight * ent.Comp.Height))
            : Loc.GetString("humanoid-appearance-component-unknown-species");
        // EE edit - height-End

        args.PushText(Loc.GetString("humanoid-appearance-component-examine", ("user", identity), ("age", age), ("height", height), ("species", species)));
    }

    /// <summary>
    /// Takes ID of the species prototype, returns UI-friendly name of the species.
    /// </summary>
    public string GetSpeciesRepresentation(ProtoId<SpeciesPrototype> species, string? customespeciename) // Starlight - Edit
    {
        if (ProtoMan.TryIndex(species, out var speciesPrototype))
        {
            if (!string.IsNullOrEmpty(customespeciename)) // Starlight
                return customespeciename + " (" + Loc.GetString(speciesPrototype.Name) + ")"; // Starlight - custom name is player input, not a LocId

            return Loc.GetString(speciesPrototype.Name);
        }


        Log.Error("Tried to get representation of unknown species: {speciesId}");
        return Loc.GetString("humanoid-appearance-component-unknown-species");
    }

    /// <summary>
    /// Takes ID of the species prototype and an age, returns an approximate description
    /// </summary>
    public string GetAgeRepresentation(ProtoId<SpeciesPrototype> species, int age)
    {
        if (!ProtoMan.TryIndex(species, out var speciesPrototype))
        {
            Log.Error("Tried to get age representation of species that couldn't be indexed: " + species);
            return Loc.GetString("identity-age-young");
        }

        if (age < speciesPrototype.YoungAge)
        {
            return Loc.GetString("identity-age-young");
        }

        if (age < speciesPrototype.OldAge)
        {
            return Loc.GetString("identity-age-middle-aged");
        }

        return Loc.GetString("identity-age-old");
    }

    // WL-Height-Start
    public string GetHeightRepresentation(int height)
    {
        return Loc.GetString("identity-height", ("height", MathF.Round(height / 10f) * 10));
    }
    // WL-Height-End
}
