using System;
using UnityEngine;
using Xui.Shared.Panel.Client;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Shared.Panel.View
{
    // A page this player may not use yet: how to get access, as holdfast-ui-design's Locked state asks.
    // Settings' Server section is drawn this way for a player with no setting category, since Appearance keeps the tab open to everyone (phase 14).
    // With no other tab to use, the player is most likely not logged in, so Unlock is offered; otherwise the page's own words say what is missing.
    public sealed class LockedView : ILayoutView
    {
        public const string Layout = "locked";
        public const string LockedText = "Admin tools are locked. If you are an admin, Unlock proves your login to the server. Otherwise log in with rc login first.";
        private const int OnlyThisTab = 1;

        private readonly UiKit _kit;
        private readonly PanelPresenter _presenter;
        private readonly Action _unlock;

        public LockedView(UiKit kit, PanelPresenter presenter, Action unlock)
        {
            _kit = kit;
            _presenter = presenter;
            _unlock = unlock;
        }

        public void Build(Transform body, PanelPage page)
        {
            bool nothingElse = page == null || _presenter.Book.Visible().Count <= OnlyThisTab;
            GameObject box = _kit.Parts.Node("Note", body);
            _kit.Parts.Column(box, Sizes.Group, KitParts.Even(Sizes.Pad));
            KitParts.Grow(box).flexibleHeight = 1f;
            _kit.Parts.Paragraph(box.transform, nothingElse || page.Empty.Length == 0 ? LockedText : page.Empty, TextStyle.BodyDim);
            if (nothingElse) _kit.Buttons.Press(box.transform, new ButtonSpec("Unlock", _unlock, true));
        }
    }
}
