using Content.Shared.ADT.Xenobiology.Components;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.HTN.PrimitiveTasks;
using Content.Shared.DoAfter;
using Content.Server.ADT.Xenobiology.Systems;
using Robust.Shared.IoC;

namespace Content.Server.ADT.Xenobiology.HTN;

public sealed partial class SlimeLatchOperator : HTNOperator
{
    [Dependency] private IEntityManager _entManager = default!;
    private SlimeLatchSystem _slimeLatch = default!;

    [DataField]
    public string LatchKey = string.Empty;

    public override void Initialize(IDependencyCollection deps)
    {
        base.Initialize(deps);
        _slimeLatch = deps.Resolve<SlimeLatchSystem>();
    }

    public override HTNOperatorStatus Update(NPCBlackboard blackboard, float frameTime)
    {
        base.Update(blackboard, frameTime);

        var owner = blackboard.GetValue<EntityUid>(NPCBlackboard.Owner);
        var target = blackboard.GetValue<EntityUid>(LatchKey);

        if (!_entManager.TryGetComponent<SlimeComponent>(owner, out var slime))
            return HTNOperatorStatus.Failed;

        if (_slimeLatch.IsLatched((owner, slime), target))
            return HTNOperatorStatus.Finished;

        if (_entManager.HasComponent<ActiveDoAfterComponent>(owner))
            return HTNOperatorStatus.Continuing;

        return _slimeLatch.NpcTryLatch((owner, slime), target)
            ? HTNOperatorStatus.Continuing
            : HTNOperatorStatus.Failed;
    }
}

