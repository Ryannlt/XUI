namespace Xui.Shared.Commands
{
    // A command that checks who may run it on its own, through XUI's groups, so a group member's panel run reaches it too.
    public interface ISelfCheckedCommand : IConsoleCommand
    {
        bool ChecksAccess(string[] parameters);
    }
}
