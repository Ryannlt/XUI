using System;
using System.Collections.Generic;
using Holdfast.Modding;
using TMPro;
using UnityEngine;
using Xui.Shared.Panel.Kit;
using Xui.Shared.Panel.Protocol;

namespace Xui.Features.Maps.View
{
    // What only the Maps tab draws, on top of the kit: map pictures, a rotation's word marks, and its two sides with their emblems.
    public sealed class MapFaces
    {
        private const float MarkPad = 14f;
        private const string Versus = "vs";

        public MapFaces(UiKit kit, MapPictures pictures)
        {
            Kit = kit;
            Pictures = pictures;
        }

        public UiKit Kit { get; }

        public MapPictures Pictures { get; }

        // A word in a rotation's row, such as Now or Queued; it says what the color shows.
        public void Mark(Transform row, string word, Color color)
        {
            TextMeshProUGUI text = Kit.Parts.Fitted(row, word, (TextStyle.Small.Colored(color).Strong(), Sizes.Row));
            KitParts.Size(text.gameObject, text.preferredWidth + MarkPad, Sizes.Row);
        }

        // Attacking vs defending, each with the game's emblem for the faction, or its color while the game has none to give.
        public void Sides(Transform row, (string Attacking, string Defending) sides, float width)
        {
            GameObject cell = Kit.Parts.Node("Sides", row);
            KitParts.Size(cell, width, Sizes.Row);
            Kit.Parts.Row(cell, Sizes.Gap).childAlignment = TextAnchor.MiddleLeft;
            Side(cell.transform, sides.Attacking);
            Kit.Parts.Fitted(cell.transform, Versus, (TextStyle.SmallDim, Sizes.Row));
            Side(cell.transform, sides.Defending);
        }

        // Attacking's or Defending's faction pick: the first row keeps what the rotation or config says, each faction shows its color.
        public void SideDropdown(Transform column, (bool Attacking, string Picked, string FirstLabel) side, (List<string> Factions, Action<string> Picked) pick)
        {
            var request = new PopupRequest { Current = side.Picked, Picked = pick.Picked };
            request.Choices.Add(new PanelChoice { Value = string.Empty, Label = side.FirstLabel });
            foreach (string faction in pick.Factions)
            {
                request.Choices.Add(new PanelChoice { Value = faction, Label = faction });
                request.Colors[faction] = FactionColor(faction);
            }
            Kit.Choices.Dropdown(Kit.Frames.Labeled(column, new LabelSpec(side.Attacking ? "Attacking" : "Defending", Sizes.Label, side.Picked.Length > 0)), request);
        }

        public static Color FactionColor(string faction) => Enum.TryParse(faction, true, out FactionCountry country) ? FactionColors.Of(country) : Palette.Dim;

        private void Side(Transform cell, string faction)
        {
            if (Enum.TryParse(faction, true, out FactionCountry country)) Kit.Parts.Icon(cell, Kit.Sprites.MarkOf(country));
            else if (faction.Length > 0) Kit.Parts.Icon(cell, new IconSpec(null, string.Empty, Palette.Dim));
            Kit.Parts.Fitted(cell, faction.Length > 0 ? faction : "-", (TextStyle.Small, Sizes.Row));
        }
    }
}
