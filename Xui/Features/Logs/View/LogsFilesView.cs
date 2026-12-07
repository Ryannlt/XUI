using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Xui.Features.Logs.Client;
using Xui.Shared.Panel.View;

namespace Xui.Features.Logs.View
{
    // Server files: the game's own log files and today's XUI file on the left, a page of the picked one's last lines on the right, newest first.
    public sealed class LogsFilesView
    {
        private const float SourceWidth = 210f;
        private const float SourceHeight = 54f;
        private const float PagerHeight = 44f;
        private const float LineHeight = 22f;
        private const float FindHeight = 46f;
        private const float FindWidth = 270f;
        private const int Pad = 6;
        private const int SourceIndent = 12;
        private const float SourceGap = 2f;
        private const float SourceLineHeight = 21f;
        private const string XuiSource = "today";

        private readonly LogsKit _kit;
        private readonly Widgets _w;
        private readonly LogsPresenter _presenter;
        private string _find = string.Empty;

        public LogsFilesView(LogsKit kit, LogsPresenter presenter)
        {
            _kit = kit;
            _w = kit.W;
            _presenter = presenter;
        }

        private LogsFileView File => _presenter.Data.File;

        public ScrollRect Build(Transform screen)
        {
            GameObject split = _w.Node("Split", screen);
            Widgets.Size(split, 0f, 0f).flexibleHeight = 1f;
            _w.Row(split, 0f).childForceExpandHeight = true;
            Sources(split.transform);
            GameObject right = _w.Node("File", split.transform);
            LogsKit.Fit(right, 0f, 1f);
            right.GetComponent<LayoutElement>().flexibleHeight = 1f;
            _w.Column(right, 0f).childForceExpandHeight = false;
            _w.Edge(right.transform, Palette.Line, Side.Left);
            Find(right.transform);
            ScrollRect scroll = Lines(right.transform);
            Pager(right.transform);
            return scroll;
        }

        private void Sources(Transform split)
        {
            GameObject column = _w.Node("Sources", split);
            LayoutElement size = Widgets.Size(column, SourceWidth, 0f);
            size.minWidth = SourceWidth;
            size.flexibleWidth = 0f;
            size.flexibleHeight = 1f;
            _w.Column(column, SourceGap, Widgets.Even(Pad)).childForceExpandHeight = false;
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
            Widgets.Size(item, 0f, SourceHeight);
            _w.Clickable(item, picked ? Palette.AccentFill : Color.clear, () => _presenter.ReadFile(source == XuiSource && _presenter.Data.Days.Count > 0 ? _presenter.Data.Days[0] : source, 0));
            _w.Column(item, 0f, new RectOffset(SourceIndent, Pad, Pad, Pad)).childAlignment = TextAnchor.MiddleLeft;
            SourceLine(item.transform, title, TextStyle.Small);
            SourceLine(item.transform, note, TextStyle.SmallDim.Colored(Palette.Dim));
        }

        // A source's two lines share its height, the file name under the title.
        private void SourceLine(Transform item, string text, TextStyle style)
        {
            TextMeshProUGUI line = _w.Text(item, text, style);
            line.richText = false;
            line.overflowMode = TextOverflowModes.Ellipsis;
            Widgets.Size(line.gameObject, 0f, SourceLineHeight).flexibleWidth = 1f;
        }

        private void Find(Transform right)
        {
            GameObject bar = _kit.Line(right, "Find", FindHeight, new RectOffset(LogsKit.Inset, LogsKit.Inset, Pad, Pad));
            _w.Edge(bar.transform, Palette.Line, Side.Bottom);
            TMP_InputField find = _w.Field(bar.transform, "Find in this file, Enter", text => { _find = text?.Trim() ?? string.Empty; _presenter.Refresh(); });
            find.SetTextWithoutNotify(_find);
            Widgets.Size(find.gameObject, FindWidth, Segments.Height).flexibleWidth = 0f;
            _kit.Cell(bar.transform, File.Path, 0f, TextStyle.SmallDim.Aligned(TextAlignmentOptions.MidlineRight));
        }

        private ScrollRect Lines(Transform right)
        {
            GameObject area = _w.Node("Lines", right);
            Widgets.Size(area, 0f, 0f).flexibleHeight = 1f;
            ScrollRect scroll = _w.Scroll(area, 0f);
            _w.Column(scroll.content.gameObject, 0f, new RectOffset(LogsKit.Inset, LogsKit.Inset, Pad, Pad));
            if (File.Source.Length == 0) _kit.Note(scroll.content, "Pick a file on the left.", TextStyle.SmallDim);
            else if (File.Problem.Length > 0) _kit.Note(scroll.content, File.Problem, TextStyle.SmallDim);
            foreach (string line in File.Lines) Line(scroll.content, line);
            return scroll;
        }

        private void Line(Transform list, string line)
        {
            bool hit = _find.Length > 0 && line.IndexOf(_find, StringComparison.OrdinalIgnoreCase) >= 0;
            TextMeshProUGUI text = _w.Text(list, line, hit ? TextStyle.Small.Colored(Palette.Gold) : TextStyle.Small);
            text.richText = false;
            text.overflowMode = TextOverflowModes.Ellipsis;
            Widgets.Size(text.gameObject, 0f, LineHeight).flexibleWidth = 1f;
        }

        private void Pager(Transform right)
        {
            GameObject bar = _kit.Line(right, "Pager", PagerHeight);
            _w.Edge(bar.transform, Palette.Line, Side.Top);
            _kit.Cell(bar.transform, $"Page {File.Page + 1} of {File.Pages}, newest first, {FileTail.PageLines} lines a page.", 0f, TextStyle.SmallDim);
            if (File.Source.Length == 0) return;

            if (File.Page + 1 < File.Pages) _kit.Button(bar.transform, "Older", false, () => _presenter.ReadFile(File.Source, File.Page + 1));
            if (File.Page > 0) _kit.Button(bar.transform, "Newest", false, () => _presenter.ReadFile(File.Source, 0));
            _kit.Button(bar.transform, "Read again", false, () => _presenter.ReadFile(File.Source, File.Page));
        }

        private static string ShortName(string path)
        {
            string clean = path.Replace('\\', '/');
            return clean.Substring(clean.LastIndexOf('/') + 1);
        }
    }
}
