using System.Text;
using System.Text.RegularExpressions;
using CRC3D3.CustomScripts.Index;

namespace CRC3D3.CustomScripts.Patching;

/// <summary>Reads unified diff as <c>diff -u</c> and <c>git diff</c> write it.</summary>
/// <remarks>
/// Each hunk ends by its <c>@@</c> counts, so trailers such as <c>-- </c> of <c>git format-patch</c> are no hunk lines.
/// Line numbers of <c>@@</c> are not kept: hunks match by content.
/// </remarks>
internal static class PatchParser
{
    private const string DevNull = "/dev/null";

    private static readonly UTF8Encoding _utf8 = new(false, true);
    private static readonly Regex _hunkHeader = new(@"^@@ -\d+(?:,(\d+))? \+\d+(?:,(\d+))? @@");

    /// <summary>Parses patch file.</summary>
    /// <param name="source">Patch file as <c>mod/file</c>.</param>
    /// <param name="data">File bytes, UTF-8, BOM and CRLF allowed.</param>
    /// <returns>Sections in file order; refused sections carry their reason.</returns>
    internal static PatchFile Parse(string source, byte[] data)
    {
        List<string> lines;
        try
        {
            lines = SplitLines(data);
        }
        catch (DecoderFallbackException)
        {
            return new PatchFile([], ["invalid UTF-8"]);
        }

        var sections = new List<PatchSection>();
        var problems = new List<string>();
        int i = 0;
        while (i < lines.Count)
        {
            if (IsSectionStart(lines, i))
            {
                sections.Add(ReadSection(source, lines, ref i));
                continue;
            }

            if (IsBinary(lines[i]))
            {
                problems.Add("binary patch ignored");
            }

            i++;
        }

        if (sections.Count == 0)
        {
            problems.Add("no sections");
        }

        return new PatchFile(sections, problems);
    }

    private static List<string> SplitLines(byte[] data)
    {
        int skip = data.Length >= 3 && data[0] == 0xEF && data[1] == 0xBB && data[2] == 0xBF ? 3 : 0;
        string[] parts = _utf8.GetString(data, skip, data.Length - skip).Split('\n');
        var lines = new List<string>(parts.Length);
        foreach (string part in parts)
        {
            lines.Add(part.EndsWith("\r", StringComparison.Ordinal) ? part.Substring(0, part.Length - 1) : part);
        }

        // Final LF ends last line: no empty line after it.
        if (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return lines;
    }

    private static bool IsSectionStart(List<string> lines, int i) =>
        i + 1 < lines.Count && lines[i].StartsWith("--- ", StringComparison.Ordinal) && lines[i + 1].StartsWith("+++ ", StringComparison.Ordinal);

    private static bool IsBinary(string line) => line.StartsWith("Binary files ", StringComparison.Ordinal) || line == "GIT binary patch";

    private static PatchSection ReadSection(string source, List<string> lines, ref int i)
    {
        string oldRaw = lines[i].Substring(4);
        string newRaw = lines[i + 1].Substring(4);
        i += 2;
        string oldName;
        string newName;
        try
        {
            oldName = Name(oldRaw);
            newName = Name(newRaw);
        }
        catch (Exception e) when (e is FormatException or OverflowException or DecoderFallbackException)
        {
            return new PatchSection(source, Cut(newRaw), [], "bad file name");
        }

        string oldSegment = ScriptKey.LastSegment(oldName);
        string newSegment = ScriptKey.LastSegment(newName);
        string target = newName == DevNull ? oldSegment : newSegment;
        string refused = oldName == DevNull || newName == DevNull ? "adding or deleting files is not supported"
            : !string.Equals(oldSegment, newSegment, StringComparison.OrdinalIgnoreCase) ? "rename: " + oldSegment + " -> " + newSegment
            : ScriptKey.FromRequest(target) == null ? "not a .ks file"
            : null;

        var hunks = new List<PatchHunk>();
        string hunkError = null;
        while (i < lines.Count && hunkError == null)
        {
            if (lines[i].StartsWith("@@", StringComparison.Ordinal))
            {
                PatchHunk hunk = ReadHunk(lines, ref i, hunks.Count + 1, out hunkError);
                if (hunk != null)
                {
                    hunks.Add(hunk);
                }

                continue;
            }

            if (IsSectionStart(lines, i) || IsBinary(lines[i]))
            {
                break;
            }

            // Change line after counted hunk: counts are wrong, and hunk would apply without it. "-- " is git format-patch trailer.
            if (hunks.Count > 0 && (lines[i].StartsWith("+", StringComparison.Ordinal) || (lines[i].StartsWith("-", StringComparison.Ordinal) && lines[i] != "-- ")))
            {
                hunkError = "hunk " + hunks.Count + ": counts do not fit";
                break;
            }

            // Text after hunk (trailer, free text) is no part of section.
            i++;
        }

        refused ??= hunkError ?? (hunks.Count == 0 ? "no hunks" : null);
        return new PatchSection(source, target, hunks, refused);
    }

    /// <summary>Reads hunk at <paramref name="i"/>.</summary>
    /// <returns>Hunk, or <see langword="null"/> with <paramref name="error"/> set.</returns>
    private static PatchHunk ReadHunk(List<string> lines, ref int i, int number, out string error)
    {
        string prefix = "hunk " + number + ": ";
        Match header = _hunkHeader.Match(lines[i]);
        i++;
        if (!header.Success)
        {
            error = prefix + "bad line";
            return null;
        }

        if (!TryCount(header.Groups[1], out int oldLeft) || !TryCount(header.Groups[2], out int newLeft))
        {
            error = prefix + "bad line";
            return null;
        }

        var oldLines = new List<string>();
        var newLines = new List<string>();
        while (oldLeft > 0 || newLeft > 0)
        {
            if (i >= lines.Count)
            {
                error = prefix + "counts do not fit";
                return null;
            }

            string line = lines[i];
            i++;
            char kind = line.Length == 0 ? ' ' : line[0];
            if (kind == '\\')
            {
                continue;
            }

            if (kind is not (' ' or '-' or '+'))
            {
                error = prefix + "bad line";
                return null;
            }

            bool toOld = kind != '+';
            bool toNew = kind != '-';
            if ((toOld && oldLeft == 0) || (toNew && newLeft == 0))
            {
                error = prefix + "counts do not fit";
                return null;
            }

            string text = LineText(line);
            if (toOld)
            {
                oldLines.Add(text);
                oldLeft--;
            }

            if (toNew)
            {
                newLines.Add(text);
                newLeft--;
            }
        }

        // "\ No newline at end of file" after last line has no effect.
        while (i < lines.Count && lines[i].StartsWith("\\", StringComparison.Ordinal))
        {
            i++;
        }

        error = oldLines.Count == 0 ? prefix + "no old lines"
            : oldLines.SequenceEqual(newLines, StringComparer.Ordinal) ? prefix + "changes nothing"
            : null;
        return error == null ? new PatchHunk(number, oldLines, newLines) : null;
    }

    private static bool TryCount(Group group, out int count)
    {
        count = 1;
        return !group.Success || int.TryParse(group.Value, out count);
    }

    /// <summary>Line text without kind character and without BOM that diff copies from script start.</summary>
    private static string LineText(string line)
    {
        string text = line.Length == 0 ? "" : line.Substring(1);
        return text.StartsWith("﻿", StringComparison.Ordinal) ? text.Substring(1) : text;
    }

    /// <summary>File name of header line: cut at tab (timestamp follows), C-style quotes removed.</summary>
    private static string Name(string raw)
    {
        string name = Cut(raw);
        return name.Length >= 2 && name[0] == '"' && name[name.Length - 1] == '"' ? Unquote(name.Substring(1, name.Length - 2)) : name;
    }

    private static string Cut(string raw)
    {
        int tab = raw.IndexOf('\t');
        return tab < 0 ? raw : raw.Substring(0, tab);
    }

    /// <summary>Removes C escapes as git writes them, e.g. octal UTF-8 bytes of non-ASCII names.</summary>
    private static string Unquote(string quoted)
    {
        var bytes = new List<byte>();
        for (int i = 0; i < quoted.Length; i++)
        {
            char c = quoted[i];
            if (c != '\\' || i + 1 == quoted.Length)
            {
                int length = char.IsHighSurrogate(c) && i + 1 < quoted.Length ? 2 : 1;
                bytes.AddRange(_utf8.GetBytes(quoted.Substring(i, length)));
                i += length - 1;
                continue;
            }

            char e = quoted[++i];
            if (e is >= '0' and <= '7' && i + 2 < quoted.Length)
            {
                bytes.Add(Convert.ToByte(quoted.Substring(i, 3), 8));
                i += 2;
                continue;
            }

            bytes.Add(e switch
            {
                'n' => (byte)'\n',
                't' => (byte)'\t',
                'r' => (byte)'\r',
                'a' => 7,
                'b' => 8,
                'f' => 12,
                'v' => 11,
                _ => (byte)e,
            });
        }

        return _utf8.GetString([.. bytes]);
    }
}
