using System;
using XUIExample.Shared.Panel.Protocol;

namespace XUIExample.Shared.Panel.Join
{
    // One setting, declared once: its row in Settings > Mods, its typed rc and its config line all come from here.
    // The config line holds the lasting value. A change made in XUI lasts until the map changes, when the game loads the mod anew.
    public sealed class ModuleSetting
    {
        private readonly PanelOption _option;

        public ModuleSetting(PanelOption option)
        {
            _option = option;
            Value = ConfigValue = option.Value;
        }

        public string Name => _option.Name;

        // After a change made in XUI or with rc, and after the config line was read.
        public event Action Changed;

        public string Value { get; private set; }

        public string ConfigValue { get; private set; }

        public bool IsOn => Value == OptionReader.On;

        public double Number => OptionReader.TryNumber(Value, out double number) ? number : 0;

        // Shown after the box, as s or m.
        public ModuleSetting Unit(string unit)
        {
            _option.Unit = unit;
            return this;
        }

        public bool TrySet(string text, out string answer)
        {
            if (!OptionReader.TryRead(_option, text, out string value, out answer)) return false;

            Value = value;
            answer = $"{OptionReader.NameOf(_option)} is now {Shown()}.";
            Changed?.Invoke();
            return true;
        }

        public bool TryConfigure(string text, out string error)
        {
            if (!OptionReader.TryRead(_option, text, out string value, out error)) return false;

            Value = ConfigValue = value;
            Changed?.Invoke();
            return true;
        }

        public string Describe() => $"{OptionReader.NameOf(_option)} is {Shown()}.";

        // setWords is what an admin types before the setting's name, configWords what a config line starts with.
        public PanelEntry Entry(string setWords, string configWords)
        {
            bool isSwitch = _option.Type == OptionTypes.Flag;
            PanelOption option = SharedOptions.Expand(_option, Value);
            option.ConfigValue = ConfigValue;
            if (isSwitch) option.Name = "on";
            return new PanelEntry
            {
                Id = Name, Label = OptionReader.NameOf(_option), Help = _option.Description, Template = $"{setWords} {Name} {{{option.Name}}}",
                Lines = { $"{configWords}:{Name}:{Value}" }, Options = { option },
            };
        }

        private string Shown()
        {
            if (_option.Type == OptionTypes.Flag) return IsOn ? "on" : "off";
            if (Value.Length == 0) return "empty";
            return _option.Unit.Length > 0 ? $"{Value} {_option.Unit}" : Value;
        }
    }
}
