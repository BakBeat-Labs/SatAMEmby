using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace SaturdayMorningSpecial.Blocks
{
    /// <summary>
    /// Detects multi-part episode titles such as "The Ultimate Doom (1)",
    /// "The M.A.S.S. Device: Part 3", "Weirdmageddon Part 1" or "Homecoming - Pt. 2 of 3".
    /// </summary>
    public static class MultipartParser
    {
        private static readonly Regex[] Patterns =
        {
            // "Title (1)", "Title (Part 1)", "Title [2 of 3]"
            new Regex(@"^(?<base>.+?)\s*[\(\[]\s*(?:part|pt\.?)?\s*(?<num>\d{1,2})\s*(?:of\s*\d{1,2})?\s*[\)\]]\s*$",
                RegexOptions.IgnoreCase | RegexOptions.Compiled),
            // "Title: Part 1", "Title - Pt. 2", "Title Part 3 of 5"
            new Regex(@"^(?<base>.+?)\s*[:,\-–—]?\s*\b(?:part|pt\.?)\s*(?<num>\d{1,2})\b(?:\s*of\s*\d{1,2})?\s*$",
                RegexOptions.IgnoreCase | RegexOptions.Compiled),
            // "Title: Part One" .. "Part Ten"
            new Regex(@"^(?<base>.+?)\s*[:,\-–—]?\s*\b(?:part|pt\.?)\s+(?<word>one|two|three|four|five|six|seven|eight|nine|ten)\b\s*$",
                RegexOptions.IgnoreCase | RegexOptions.Compiled)
        };

        private static readonly Dictionary<string, int> WordNumbers = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            { "one", 1 }, { "two", 2 }, { "three", 3 }, { "four", 4 }, { "five", 5 },
            { "six", 6 }, { "seven", 7 }, { "eight", 8 }, { "nine", 9 }, { "ten", 10 }
        };

        public static bool TryParse(string title, out string baseTitle, out int part)
        {
            baseTitle = null;
            part = 0;

            if (string.IsNullOrWhiteSpace(title))
            {
                return false;
            }

            foreach (var pattern in Patterns)
            {
                var match = pattern.Match(title);
                if (!match.Success)
                {
                    continue;
                }

                if (match.Groups["num"].Success)
                {
                    part = int.Parse(match.Groups["num"].Value);
                }
                else if (match.Groups["word"].Success)
                {
                    part = WordNumbers[match.Groups["word"].Value];
                }

                if (part <= 0)
                {
                    continue;
                }

                baseTitle = match.Groups["base"].Value.TrimEnd(' ', ':', ',', '-', '–', '—');
                if (baseTitle.Length == 0)
                {
                    baseTitle = null;
                    part = 0;
                    return false;
                }

                return true;
            }

            return false;
        }
    }
}
