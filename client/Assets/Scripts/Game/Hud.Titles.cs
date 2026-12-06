using System.Collections.Generic;
using UnityEngine;

namespace ExaltedSanctum.Game
{
    public sealed partial class Hud
    {
        private const float CardNameX = 51f, CardNameW = 138.45f, CardWrapSize = 16f, CardWrapPitch = 10.4f, CardMinSize = 14f;

        private static void DrawCardName(string name, string title, bool guild)
        {
            var white = Color.white;
            float centre = guild ? 17f : 24f;
            if (title.Length == 0)
            {
                HudArt.Text(new Rect(CardNameX, centre - 12f, 150, 24), name, 18f, white, TextAnchor.MiddleLeft, HudArt.Look.Shadows, 14f);
                Record(name, 1, 18f, CardNameX + HudArt.Width(name, 18f));
                return;
            }
            if (!string.Equals(name, cardName, System.StringComparison.Ordinal) || !string.Equals(title, cardTitle, System.StringComparison.Ordinal))
            {
                cardName = name; cardTitle = title;
                cardLines = LayCard(name, title, out cardSize);
                cardRecord = string.Join("|", cardLines.ToArray());
            }
            var lines = cardLines;
            float size = cardSize;
            float pitch = CardWrapPitch * size / CardWrapSize, right = 0f;
            for (int i = 0; i < lines.Count; i++)
            {
                float mid = centre + (i - (lines.Count - 1) / 2f) * pitch;
                HudArt.Text(new Rect(CardNameX, mid - 12f, CardNameW, 24), lines[i], size, white, TextAnchor.MiddleLeft, HudArt.Look.Shadows);
                right = Mathf.Max(right, CardNameX + HudArt.Width(lines[i], size));
            }
            Record(cardRecord, lines.Count, size, right);
        }

        private static string cardName, cardTitle, cardRecord;
        private static List<string> cardLines;
        private static float cardSize;

        private static List<string> LayCard(string name, string title, out float size)
        {
            var lines = new List<string>();
            size = 18f;
            string text = name + " " + title;
            while (size > CardWrapSize && HudArt.Width(text, size) > CardNameW) size -= 0.5f;
            if (size > CardWrapSize) lines.Add(text);
            else
            {
                for (size = CardWrapSize; size >= CardMinSize; size -= 1f)
                {
                    lines = Wrap(text, size);
                    if (lines.Count <= 2) break;
                }
                if (lines.Count > 2)
                {
                    size = CardMinSize;
                    string rest = string.Join(" ", lines.GetRange(1, lines.Count - 1).ToArray());
                    while (rest.Length > 1 && HudArt.Width(rest + "...", size) > CardNameW) rest = rest.Substring(0, rest.Length - 1).TrimEnd();
                    lines = new List<string> { lines[0], rest + "..." };
                }
            }
            return lines;
        }

        private static List<string> Wrap(string text, float size)
        {
            var lines = new List<string>();
            string current = "";
            foreach (var word in text.Split(' '))
            {
                string tried = current.Length == 0 ? word : current + " " + word;
                if (current.Length > 0 && HudArt.Width(tried, size) > CardNameW) { lines.Add(current); current = word; }
                else current = tried;
            }
            if (current.Length > 0) lines.Add(current);
            return lines;
        }

        private static void Record(string text, int lines, float size, float right)
        {
        }
    }
}
// Last modified by raymond at 12:52 AM EST December 6th, 2026
