using System.Text;

namespace Doomer.Services
{
    // The line of a batch that runs a source port, taken apart the way cmd and the source port do, so one written by
    // hand is understood however its options are ordered and whether or not its paths are quoted. Paths come without
    // their quotes and the arguments as written; both still have their "%" doubled.
    // FirstLine and LineCount say which lines it takes (more than one when they're joined with "^"), and Prefix is what
    // comes before the executable on them, e.g. "@" or "start "" ".
    public record BatchCommand(int FirstLine, int LineCount, string Prefix, string Executable, bool UsesOptions,
        string IWad, IReadOnlyList<string> Files, string Arguments)
    {
        // The source ports' names. A token with one of these is the executable, whatever comes before it.
        private static readonly string[] SourcePortNames = ["zdoom", "dsda", "prboom"];

        // Commands of cmd's own that a line can start with, whose operands aren't a source port's.
        private static readonly string[] CmdCommands = ["if", "for", "echo", "set", "cd", "copy", "xcopy", "move", "ren", "del"];

        // The first line with a command, or null when none has an IWAD and at least one file.
        public static BatchCommand? Find(IReadOnlyList<string> lines)
        {
            for (var first = 0; first < lines.Count; first++)
            {
                var text = new StringBuilder(lines[first]);
                var count = 1;

                // A "^" at the end of a line continues it on the next one.
                while (EndsInCaret(text) && first + count < lines.Count)
                    text.Remove(text.Length - 1, 1).Append(lines[first + count++]);

                if (Parse(text.ToString()) is { } command)
                    return command with { FirstLine = first, LineCount = count };

                first += count - 1;
            }

            return null;
        }

        // "^^" is a literal caret.
        private static bool EndsInCaret(StringBuilder text)
        {
            var carets = 0;
            while (carets < text.Length && text[^(carets + 1)] == '^')
                carets++;
            return carets % 2 == 1;
        }

        private static BatchCommand? Parse(string line)
        {
            var start = line.Length - line.TrimStart(' ', '\t', '@').Length;

            while (start < line.Length)
            {
                var tokens = ReadTokens(line, start, out var end);

                if (tokens.Count > 0 && (IsWord(tokens[0], "rem") || tokens[0].Raw.StartsWith("::")))
                    return null;

                if (ParseTokens(line, tokens, line[end..].Trim()) is { } command)
                    return command;

                // Past the operator ("&", "&&", "|"...), to the next command on the line. The digit is the one in "2>nul".
                start = end;
                if (start < line.Length && char.IsAsciiDigit(line[start]))
                    start++;
                while (start < line.Length && line[start] is '&' or '|' or '<' or '>' or ')' or ' ' or '\t' or '@')
                    start++;
            }

            return null;
        }

        // rest is what follows the command on its line, from the first operator on (e.g. "> log.txt"). It's kept at the
        // end of the arguments, which is where it's written back.
        private static BatchCommand? ParseTokens(string line, List<Token> tokens, string rest)
        {
            var exe = FindExecutable(tokens);

            if (exe < 0)
                return null;

            string? iwad = null;
            var files = new List<string>();
            var arguments = new List<string>();
            var usesFile = false;
            var i = exe + 1;

            // Files given without an option come right after the executable.
            for (; i < tokens.Count && !tokens[i].IsOption; i++)
                files.Add(tokens[i].Value);

            // DSDA Doom also takes them as <iwad> <wad> [<file>...]. So could a source port with an unknown name, but then
            // only a full path to it and to a WAD tell it from any other program. A -file after them stays in the
            // arguments, which is where the user typed it.
            var positional = files.Count > 1 && !tokens.Skip(i).Any(t => IsWord(t, "-iwad")) && (IsDSDADoom(tokens[exe].Value) ||
                (!IsSourcePort(tokens[exe]) && Path.IsPathRooted(tokens[exe].Value) && HasExtension(files[0], ".wad", ".iwad")));

            for (; i < tokens.Count; i++)
            {
                if (iwad is null && IsWord(tokens[i], "-iwad") && i + 1 < tokens.Count)
                {
                    iwad = tokens[++i].Value;
                }
                else if (!positional && !usesFile && IsWord(tokens[i], "-file"))
                {
                    usesFile = true;
                    while (i + 1 < tokens.Count && !tokens[i + 1].IsOption)
                        files.Add(tokens[++i].Value);
                }
                else
                {
                    arguments.Add(tokens[i].Raw);
                }
            }

            var usesOptions = iwad is not null;

            if (positional)
            {
                iwad = files[0];
                files.RemoveAt(0);
            }

            if (iwad is null || files.Count == 0)
                return null;

            if (rest.Length > 0)
                arguments.Add(rest);

            return new BatchCommand(0, 1, line[..tokens[exe].Start], tokens[exe].Value, usesOptions, iwad, files, string.Join(' ', arguments));
        }

        // The executable's token, or -1. Usually the first one, but "start", "call" or "if exist <file>" can come before.
        private static int FindExecutable(List<Token> tokens)
        {
            for (var i = 0; i < tokens.Count && !tokens[i].IsOption; i++)
            {
                if (IsSourcePort(tokens[i]) && (i == 0 || !IsWord(tokens[i - 1], "exist")))
                    return i;
            }

            var first = 0;

            if (tokens.Count > 0 && IsWord(tokens[0], "call"))
            {
                first = 1;
            }
            else if (tokens.Count > 0 && IsWord(tokens[0], "start"))
            {
                first = 1;

                // Its window title, which is always quoted, and its own options. "/d" is followed by a folder.
                if (first < tokens.Count && tokens[first].Raw.StartsWith('"'))
                    first++;
                while (first < tokens.Count && tokens[first].Raw.StartsWith('/'))
                    first += IsWord(tokens[first], "/d") ? 2 : 1;
            }

            return first < tokens.Count && !tokens[first].IsOption && !CmdCommands.Any(c => IsWord(tokens[first], c)) ? first : -1;
        }

        private static bool IsSourcePort(Token token) =>
            HasExtension(token.Value, "", ".exe") && SourcePortNames.Any(n => FileName(token.Value).Contains(n, StringComparison.OrdinalIgnoreCase));

        // "E:\dsda\dsda-doom.exe", "dsda-doom", "C:\Games\DSDA Doom\dsda-doom-0.29.exe"...
        public static bool IsDSDADoom(string executable) =>
            FileName(executable).Contains("dsda", StringComparison.OrdinalIgnoreCase) ||
            FileName(executable).Contains("prboom", StringComparison.OrdinalIgnoreCase);

        private static string FileName(string path) => Path.GetFileName(path);

        // A version in the name ("dsda-doom-0.29") isn't an extension.
        private static bool HasExtension(string path, params string[] extensions)
        {
            var extension = Path.GetExtension(path);
            if (extension.Length > 1 && extension.Skip(1).All(char.IsAsciiDigit))
                extension = "";
            return extensions.Contains(extension, StringComparer.OrdinalIgnoreCase);
        }

        private static bool IsWord(Token token, string word) => string.Equals(token.Raw, word, StringComparison.OrdinalIgnoreCase);

        private readonly record struct Token(int Start, string Raw)
        {
            public string Value => Raw.Replace("\"", "");

            public bool IsOption => Raw.StartsWith('-') || Raw.StartsWith('+');
        }

        // Splits the line at the spaces outside quotes, up to the first operator outside them, where end is left.
        private static List<Token> ReadTokens(string line, int start, out int end)
        {
            var tokens = new List<Token>();
            var tokenStart = -1;
            var quoted = false;

            for (end = start; end < line.Length; end++)
            {
                var c = line[end];

                if (c == '"')
                {
                    quoted = !quoted;
                }
                else if (!quoted && c is ' ' or '\t')
                {
                    AddToken(end);
                    continue;
                }
                else if (!quoted && (c is '&' or '|' or '<' or '>' || (c == ')' && tokenStart < 0)))
                {
                    // The digit in "2>nul" is part of the operator.
                    if (c is '<' or '>' && tokenStart >= 0 && tokenStart == end - 1 && char.IsAsciiDigit(line[tokenStart]))
                    {
                        end = tokenStart;
                        tokenStart = -1;
                    }

                    break;
                }

                if (tokenStart < 0)
                    tokenStart = end;

                // An escaped character is never an operator.
                if (!quoted && c == '^' && end + 1 < line.Length)
                    end++;
            }

            AddToken(end);
            return tokens;

            void AddToken(int tokenEnd)
            {
                if (tokenStart >= 0)
                    tokens.Add(new Token(tokenStart, line[tokenStart..tokenEnd]));
                tokenStart = -1;
            }
        }
    }
}
