using System;
using Xui.Shared.Config;

namespace Xui.Features.Logs
{
    // Registered on clients too, since every mod_variable line reaches them and an unknown key logs a warning.
    public sealed class HostConfigVariable : IConfigVariable
    {
        private readonly Action<string> _set;

        public HostConfigVariable(Action<string> set)
        {
            _set = set;
        }

        public string Key => "LogsHostConfig";

        public bool Validate(string value) => value.Trim().Length > 0 && value.IndexOfAny(new[] { '/', '\\' }) < 0;

        public void Apply(string value) => _set(value.Trim());
    }
}
