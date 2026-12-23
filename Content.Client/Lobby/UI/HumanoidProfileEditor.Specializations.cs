// SPDX-FileCopyrightText: 2026 sablerti <work.feliks@proton.me>
// SPDX-License-Identifier: AGPL-3.0-or-later

// Wormix: character specializations

using System.Linq;
using System.Numerics;
using Content.Client._Wormix.Lobby.UI;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client.Lobby.UI;

public sealed partial class HumanoidProfileEditor
{
    private readonly List<ProtoId<SpecializationPrototype>> _specializationMenu = new();

    private SpecializationConfirmWindow? _specConfirmWindow;
    private SpecializationHelpWindow? _specHelpWindow;
    private (bool Main, int Id, int PreviousId)? _pendingSpec;

    private ProtoId<SpecializationPrototype>? SpecFromMenuId(int id)
    {
        return id > 0 && id <= _specializationMenu.Count
            ? (ProtoId<SpecializationPrototype>?) _specializationMenu[id - 1]
            : null;
    }

    private int SpecToMenuId(ProtoId<SpecializationPrototype>? spec)
    {
        if (spec is not { } id)
            return 0;

        var index = _specializationMenu.IndexOf(id);
        return index + 1;
    }

    private void PopulateSpecializationInfo()
    {
        SpecializationInfo.RemoveAllChildren();

        var jobsBySpec = new Dictionary<ProtoId<SpecializationPrototype>, List<JobPrototype>>();
        var specialJobs = new List<(JobPrototype Job, List<SpecializationRequirement> Requirements)>();
        var noReqJobs = new List<JobPrototype>();
        foreach (var job in _prototypeManager.EnumeratePrototypes<JobPrototype>())
        {
            if (!job.SetPreference)
                continue;

            // Inverted requirements are exclusions (e.g. CC crew can't be
            // assistants), they don't unlock the job for a specialization.
            var requirements = _entManager.System<SharedRoleSystem>().GetRoleRequirements(job)?
                .OfType<SpecializationRequirement>()
                .Where(r => !r.Inverted)
                .ToList();
            if (requirements is not { Count: > 0 })
            {
                noReqJobs.Add(job);
                continue;
            }

            // A single plain requirement means the job belongs to its department's
            // icon row; anything else is a special case shown with details.
            if (requirements.Count == 1 && !requirements[0].MainOnly && !requirements[0].AdditionalOnly)
            {
                jobsBySpec.GetOrNew(requirements[0].Specialization).Add(job);
            }
            else
            {
                specialJobs.Add((job, requirements));
            }
        }

        foreach (var spec in _prototypeManager.EnumeratePrototypes<SpecializationPrototype>())
        {
            // Specs without jobs (e.g. CentralCommand) are not shown in the list.
            if (!jobsBySpec.TryGetValue(spec.ID, out var jobs) || jobs.Count == 0)
                continue;

            var container = new BoxContainer
            {
                Orientation = LayoutOrientation.Vertical,
                Margin = new Thickness(0, 0, 0, 10),
            };

            container.AddChild(new Label { Text = Loc.GetString(spec.Name) });

            jobs.Sort((a, b) => string.Compare(a.LocalizedName, b.LocalizedName, StringComparison.CurrentCulture));
            container.AddChild(MakeJobIconRow(jobs));

            SpecializationInfo.AddChild(container);
        }

        if (specialJobs.Count == 0)
            return;

        var special = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            Margin = new Thickness(0, 0, 0, 10),
        };
        special.AddChild(new Label { Text = Loc.GetString("humanoid-profile-editor-specialization-special-title") });

        specialJobs.Sort((a, b) => string.Compare(a.Job.LocalizedName, b.Job.LocalizedName, StringComparison.CurrentCulture));
        foreach (var (job, reqs) in specialJobs)
        {
            var requirements = string.Join(
                $" {Loc.GetString("humanoid-profile-editor-specialization-req-join")} ",
                reqs.Select(SpecRequirementText));

            special.AddChild(new Label
            {
                Text = Loc.GetString("humanoid-profile-editor-specialization-special-entry",
                    ("job", job.LocalizedName),
                    ("requirements", requirements)),
            });
        }

        SpecializationInfo.AddChild(special);

        if (noReqJobs.Count == 0)
            return;

        // Whitelisted jobs are not shown in the no-requirement category.
        noReqJobs.RemoveAll(j => j.Whitelisted);

        noReqJobs.Sort((a, b) => string.Compare(a.LocalizedName, b.LocalizedName, StringComparison.CurrentCulture));
        var noReq = new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            Margin = new Thickness(0, 0, 0, 10),
        };
        noReq.AddChild(new Label { Text = Loc.GetString("humanoid-profile-editor-specialization-no-req-title") });
        noReq.AddChild(MakeJobIconRow(noReqJobs));
        SpecializationInfo.AddChild(noReq);
    }

    private string SpecRequirementText(SpecializationRequirement req)
    {
        var specName = Loc.GetString(_prototypeManager.Index(req.Specialization).Name);
        var key = req.MainOnly
            ? "humanoid-profile-editor-specialization-req-main"
            : req.AdditionalOnly
                ? "humanoid-profile-editor-specialization-req-additional"
                : "humanoid-profile-editor-specialization-req-any";
        return Loc.GetString(key, ("spec", specName));
    }

    private WrapContainer MakeJobIconRow(List<JobPrototype> jobs)
    {
        var wrap = new WrapContainer
        {
            LayoutAxis = Axis.Horizontal,
            SeparationOverride = 6,
            CrossSeparationOverride = 4,
        };

        foreach (var job in jobs)
        {
            wrap.AddChild(new TextureRect
            {
                Texture = _sprite.Frame0(_prototypeManager.Index(job.Icon).Icon),
                TextureScale = new Vector2(2, 2),
                ToolTip = job.LocalizedName,
            });
        }

        return wrap;
    }

    private void UpdateJobsLock()
    {
        var locked = Profile is { MainSpecialization: null };
        JobsContent.Visible = !locked;
        JobsLocked.Visible = locked;
    }

    private void UpdateSpecializationHint()
    {
        if (Profile is not { } profile)
        {
            SpecializationHint.Text = string.Empty;
            return;
        }

        if (profile.Age < HumanoidCharacterProfile.AdditionalSpecializationMinAge)
        {
            SpecializationHint.Text = Loc.GetString("humanoid-profile-editor-specialization-hint-age",
                ("age", HumanoidCharacterProfile.AdditionalSpecializationMinAge));
            return;
        }

        var saved = (HumanoidCharacterProfile?) _preferencesManager.Preferences?.SelectedCharacter;
        SpecializationHint.Text = saved?.MainSpecialization != null || saved?.AdditionalSpecialization != null
            ? Loc.GetString("humanoid-profile-editor-specialization-hint-locked")
            : string.Empty;
    }

    private void TrySelectSpecialization(bool main, OptionButton.ItemSelectedEventArgs args)
    {
        var button = main ? MainSpecializationButton : AdditionalSpecializationButton;
        var previousId = main ? SpecToMenuId(Profile?.MainSpecialization) : SpecToMenuId(Profile?.AdditionalSpecialization);

        // Clearing is always allowed; the server keeps the locked value anyway.
        if (args.Id == 0)
        {
            button.SelectId(args.Id);
            ApplySpecialization(main, null);
            return;
        }

        var spec = SpecFromMenuId(args.Id);
        if (spec is not { } specId)
            return;

        _pendingSpec = (main, args.Id, previousId);
        _specConfirmWindow ??= new SpecializationConfirmWindow();
        _specConfirmWindow.SetSpec(Loc.GetString(_prototypeManager.Index(specId).Name));
        _specConfirmWindow.OnClose -= OnSpecializationConfirmClosed;
        _specConfirmWindow.OnClose += OnSpecializationConfirmClosed;
        _specConfirmWindow.OpenCentered();
    }

    private void OnSpecializationConfirmClosed()
    {
        if (_pendingSpec is not { } pending)
            return;

        _pendingSpec = null;

        var button = pending.Main ? MainSpecializationButton : AdditionalSpecializationButton;

        if (_specConfirmWindow!.Confirmed)
        {
            button.SelectId(pending.Id);
            ApplySpecialization(pending.Main, SpecFromMenuId(pending.Id));

            // Specializations are permanent, persist the character immediately.
            Save?.Invoke();
            return;
        }

        button.SelectId(pending.PreviousId);
    }

    private void ApplySpecialization(bool main, ProtoId<SpecializationPrototype>? spec)
    {
        Profile = main ? Profile?.WithMainSpecialization(spec) : Profile?.WithAdditionalSpecialization(spec);
        SetDirty();
        RefreshJobs();
    }

    private void UpdateSpecializations()
    {
        MainSpecializationButton.Select(SpecToMenuId(Profile?.MainSpecialization));
        AdditionalSpecializationButton.Select(SpecToMenuId(Profile?.AdditionalSpecialization));

        var saved = (HumanoidCharacterProfile?) _preferencesManager.Preferences?.SelectedCharacter;
        MainSpecializationButton.Disabled = saved?.MainSpecialization != null;
        AdditionalSpecializationButton.Disabled =
            saved?.AdditionalSpecialization != null
            || Profile is not { } profile
            || profile.Age < HumanoidCharacterProfile.AdditionalSpecializationMinAge;

        UpdateSpecializationHint();
    }
}
