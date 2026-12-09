namespace Xui.Shared.Commands
{
    public interface IConsoleCommand
    {
        string Name { get; }

        bool Validate(string[] parameters, out string errorMessage);

        // False when the command answered with a refusal, so a panel run shows it as refused; rc ignores it.
        bool Execute(int playerId, string[] parameters);
    }
}
