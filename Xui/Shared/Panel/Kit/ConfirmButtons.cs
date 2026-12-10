using System;
using System.Collections.Generic;
using UnityEngine.UI;
using Xui.Shared.Panel.Client;

namespace Xui.Shared.Panel.Kit
{
    // Every live button that asks twice, on any tab, so a timeout or another arming puts each one's own look back.
    // The presenter keeps the arming, so a rebuild while armed still shows it; keys are scoped to the tab, so two tabs never share an arming.
    public sealed class ConfirmButtons : IDisposable
    {
        private readonly PanelPresenter _presenter;
        private readonly List<(Button Button, Action<bool> Show)> _live = new();

        public ConfirmButtons(PanelPresenter presenter)
        {
            _presenter = presenter;
            _presenter.ConfirmEnded += ShowAllPlain;
        }

        public void Dispose() => _presenter.ConfirmEnded -= ShowAllPlain;

        // Called before content is drawn again, since the old buttons are going.
        public void Forget() => _live.Clear();

        // show draws the button armed (true) or plain; the click acts only on the second press within the presenter's ConfirmSeconds.
        public Action Attach(Button button, ButtonSpec spec, Action<bool> show)
        {
            string key = KeyFor(_presenter.CurrentTabKey, spec.ConfirmKey);
            _live.Add((button, show));
            show(_presenter.IsArmed(key));
            return () =>
            {
                if (_presenter.PressConfirm(key)) spec.Clicked?.Invoke();
                else show(true);
            };
        }

        public static string KeyFor(string tab, string key) => $"{tab}|{key}";

        // Buttons a detail rebuild destroyed without a full redraw are dropped here, once per timeout or arming, not once per new button.
        private void ShowAllPlain()
        {
            _live.RemoveAll(entry => entry.Button == null);
            foreach ((Button button, Action<bool> show) in _live)
            {
                show(false);
            }
        }
    }
}
