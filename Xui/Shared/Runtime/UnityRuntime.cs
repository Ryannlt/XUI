using Xui.Shared.Game;
using Xui.Shared.Logging;
using Xui.Shared.Storage;

namespace Xui.Shared.Runtime
{
    public sealed class UnityRuntime : IRuntime
    {
        public ILogSink CreateLogSink() => new UnityLogSink();

        public IClock CreateClock() => new GameClock();

        public ISettingsStore CreatePrefsStore() => new PrefsStore();

        public IRightsPosts CreateRightsPosts() => new SceneRightsPosts();

        public IServerFiles ServerFiles => ServerFilesSeam.Current;
    }
}
