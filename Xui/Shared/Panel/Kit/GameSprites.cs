using Holdfast.Modding;
using UnityEngine;

namespace Xui.Shared.Panel.Kit
{
    // The game's own pictures: a player's class icon, a faction's circle emblem (IModHud), and the game's class icon sheet.
    // HUD sprites are read each time a row is drawn and never kept, since they point into game assets that change with the round.
    // Without a HUD or the sheet (a server, the Unity preview, a test) every answer is null and the kit draws its letters and swatches.
    public sealed class GameSprites
    {
        private const string ClassSheet = "HoldfastPlayerIcons";

        private readonly IModHud _hud;
        private readonly GameSheets _sheets;

        public GameSprites(IModHud hud, GameSheets sheets)
        {
            _hud = hud;
            _sheets = sheets;
        }

        // The HUD's icon for a spawned player first, then the sheet's icon for the class they last spawned as (the sheet names each icon after the class).
        public Sprite ClassOf(int playerId, PlayerClass playerClass)
        {
            if (_hud != null && _hud.TryGetPlayerSprites(playerId, out UIPlayerSpriteDetails sprites) && sprites.ClassSprite != null) return sprites.ClassSprite;
            return _sheets?.Get(ClassSheet, playerClass.ToString());
        }

        public Sprite EmblemOf(FactionCountry faction) => _hud != null && _hud.TryGetFactionSprites(faction, out UIFactionSpriteDetails sprites) ? sprites.CircleEmblem : null;

        // A faction's mark wherever one shows (Players' sections, Maps' sides): the game's emblem, or the faction's color until the game has one.
        public IconSpec MarkOf(FactionCountry faction) => new(EmblemOf(faction), string.Empty, FactionColors.Of(faction));
    }
}
