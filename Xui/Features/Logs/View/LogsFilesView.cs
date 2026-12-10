using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Logs.Client;
using Xui.Shared.Panel.Kit;

namespace Xui.Features.Logs.View
{
    // Server files: the game's own log files and today's XUI file on the left, a page of the picked one's last lines on the right, newest first.
    public sealed class LogsFilesView
    {
        private const float SourceWidth = 210f;
        private const float SourceHeight = 54f;
        private const float PagerHeight = 44f;
        private const float LineHeight = 22f;
        private const int Pad = 6;
        private const int SourceIndent = 12;
        private const float SourceGap = 2f;
        private const float SourceLineHeight = 21f;
        private const string XuiSource = "today";

        private readonly UiKit _kit;
        private readonly KitParts _w;
        private readonly LogsPresenter _presenter;
        private string _find = string.Empty;

        public LogsFilesView(UiKit kit, LogsPresenter presenter)
        {
            _kit = kit;
            _w = kit.Parts;
            _presenter = presenter;
        }

        private LogsFileView File => _presenter.Data.File;

        public ScrollRect Build(Transform screen)
        {
            Transform split = _kit.Frames.Split(screen);
            Sources(split);
            Transform right = _kit.Frames.Pane(split, "File");
            _w.Edge(right, Palette.Line, Side.Left);
            Find(right);
            ScrollRect scroll = Lines(right);
            Pager(right);
            return scroll;
        }

        private void Sources(Transform split)
        {
            GameObject column = _w.Node("Sources", split);
            LayoutElement size = KitParts.Size(column, SourceWidth, 0f);
            size.minWidth = SourceWidth;
            size.flexibleWidth = 0f;
            size.flexibleHeight = 1f;
            _w.Column(column, SourceGap, KitParts.Even(Pad)).childForceExpandHeight = false;
            GameLog[] logs = (GameLog[])Enum.GetValues(typeof(GameLog));
            for (int i = 0; i < logs.Length; i++)
            {
                Source(column.transform, logs[i].ToString(), i < File.Paths.Count ? File.Paths[i] : string.Empty);
            }
            Source(column.transform, XuiSource, XuiSource);
        }

        private void Source(Transform column, string source, string path)
        {
            bool xui = source == XuiSource;
            string title = xui ? "XUI day file" : $"{source} log";
            string note = xui ? XuiSource : path.Length > 0 ? ShortName(path) : "Not set";
            bool picked = string.Equals(File.Source, source, StringComparison.OrdinalIgnoreCase) || (source == XuiSource && LogFileText.TryDay(File.Source, out _));
            GameObject item = _w.Node(title, column);
            KitParts.Size(item, 0f, SourceHeight);
            _kit.Tables.Pickable(item, picked, () => _presenter.ReadFile(source == XuiSource && _presenter.Data.Days.Count > 0 ? _presenter.Data.Days[0] : source, 0));
            _w.Column(item, 0f, new RectOffset(SourceIndent, Pad, Pad, Pad)).childAlignment = TextAnchor.MiddleLeft;
            SourceLine(item.transform, title, TextStyle.Small);
            SourceLine(item.transform, note, TextStyle.SmallDim.Colored(Palette.Dim));
        }

        // A source's two lines share its height, the file name under the title.
        private void SourceLine(Transform item, string text, TextStyle style)
        {
            KitParts.Grow(_w.Text(item, text, style).gameObject, SourceLineHeight);
        }

        private void Find(Transform right)
        {
            Transform bar = _kit.Frames.Band(right, "Find", Sizes.Band);
            _kit.Fields.Search(bar, new FieldSpec(_find, "Find in this file, Enter", LogsView.SearchWidth), text =>
            {
                _find = text?.Trim() ?? string.Empty;
                _presenter.Refresh();
            });
            _kit.Tables.Cell(bar, new CellSpec(File.Path, 0f, TextStyle.SmallDim.Aligned(TextAlignmentOptions.Right)));
        }

        private ScrollRect Lines(Transform right)
        {
            GameObject area = _w.Node("Lines", right);
            KitParts.Size(area, 0f, 0f).flexibleHeight = 1f;
            ScrollRect scroll = _w.Scroll(area, 0f);
            _w.Column(scroll.content.gameObject, 0f, new RectOffset((int)Sizes.Pad, (int)Sizes.Pad, Pad, Pad));
            if (File.Source.Length == 0) _kit.Frames.Note(scroll.content, "Pick a file on the left.", TextStyle.SmallDim);
            else if (File.Problem.Length > 0) _kit.Frames.Note(scroll.content, File.Problem, TextStyle.SmallDim);
            foreach (string line in File.Lines) Line(scroll.content, line);
            return scroll;
        }

        // While finding, a line that matches reads Ink and the rest Dim.
        private void Line(Transform list, string line)
        {
            bool dimmed = _find.Length > 0 && line.IndexOf(_find, StringComparison.OrdinalIgnoreCase) < 0;
            KitParts.Grow(_w.Text(list, line, dimmed ? TextStyle.SmallDim : TextStyle.Small).gameObject, LineHeight);
        }

        private void Pager(Transform right)
        {
            GameObject bar = _kit.Tables.Line(right, PagerHeight, "Pager");
            _w.Edge(bar.transform, Palette.Line, Side.Top);
            _kit.Tables.Cell(bar.transform, new CellSpec($"Page {File.Page + 1} of {File.Pages}, newest first, {FileTail.PageLines} lines a page.", 0f, TextStyle.SmallDim));
            if (File.Source.Length == 0) return;

            if (File.Page + 1 < File.Pages) _kit.Buttons.Row(bar.transform, new ButtonSpec("Older", () => _presenter.ReadFile(File.Source, File.Page + 1)));
            if (File.Page > 0) _kit.Buttons.Row(bar.transform, new ButtonSpec("Newest", () => _presenter.ReadFile(File.Source, 0)));
            _kit.Buttons.Row(bar.transform, new ButtonSpec("Read again", () => _presenter.ReadFile(File.Source, File.Page)));
        }

        private static string ShortName(string path)
        {
            string clean = path.Replace('\\', '/');
            return clean.Substring(clean.LastIndexOf('/') + 1);
        }
    }
}
