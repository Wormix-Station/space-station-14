using Robust.Shared.GameStates;

namespace Content.Shared.Flash.Components;

/// <summary>
/// Makes an entity impossible to protect from any flashes.
/// If placed on an organ of a body, the whole body counts as flash vulnerable.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class FlashVulnerableComponent : Component;
