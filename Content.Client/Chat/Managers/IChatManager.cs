using Content.Shared.Chat;

namespace Content.Client.Chat.Managers
{
    public interface IChatManager : ISharedChatManager
    {
        public void SendMessage(string text, ChatSelectChannel channel);

        // Orion-Edit-Start
        // Goobstation - Starlight collective mind port
        /// <summary>
        ///     Will refresh perms.
        /// </summary>
        event Action? PermissionsUpdated;

        public void UpdatePermissions();
        // Orion-Edit-End
    }
}
