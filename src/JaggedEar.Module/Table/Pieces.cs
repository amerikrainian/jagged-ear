using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using JaggedEar.Core.Strings;

namespace JaggedEar.Module.Table
{
    /// <summary>Pieces that read alike, as one: "3 explorers", "1 town at 1 health".</summary>
    internal sealed class PieceGroup
    {
        public readonly List<PieceController> Pieces = new List<PieceController>();
        public string Noun;
        public string State;

        public string Label => Table.Pieces.Counted(Pieces.Count, Noun, State);
    }

    /// <summary>What pieces are called.</summary>
    internal static class Pieces
    {
        private static readonly string[] Order =
        {
            "city", "town", "explorer", "thief", "dahan", "presence", "incarna", "blight", "beast", "wilds", "disease", "badlands", "vitality", "strife",
        };

        /// <summary>The kind of a piece, a strings key ("town"), or its own title for a special token.</summary>
        public static string Noun(PieceController piece)
        {
            switch (piece)
            {
                case IslandPieceController p: return p.IslandPieceType.ToString().ToLowerInvariant();
                case BlightPieceController _: return "blight";
                case IncarnaController _: return "incarna";
                case PresenceController _: return "presence";
                case TokenController token:
                    if (token.TokenType == TokenType.Special) return token.SpecialController?.SpecialTokenTitle ?? token.SpecialController?.Title ?? "token";
                    if (token.TokenType == TokenType.Scenario) return token.GameController.ScenarioController?.SpecialTokenTitle ?? "scenario token";
                    return token.TokenType.ToString().ToLowerInvariant();
                default: return piece.Title;
            }
        }

        // What sets a piece apart from others of its kind: its health when not its usual, strife, whose
        // presence it is with several spirits at the table.
        private static string State(PieceController piece)
        {
            var parts = new List<string>();
            if (piece is IslandPieceController p)
            {
                int health = p.GetCurrentHealth();
                if (health != p.NormalMaxHealth) parts.Add(Strings.F("piece.health", health));
                if (p.HasUsableStrife) parts.Add(p.NumberOfUsableStrifes == 1 ? Strings.Get("piece.strife") : Strings.F("piece.strifes", p.NumberOfUsableStrifes));
            }
            else if (piece is PresenceController || piece is IncarnaController)
            {
                if (piece.GameController.NumberOfSpirits > 1) parts.Add(Strings.F("piece.of", piece.OwnerSpiritController.ShortTitle));
                if (piece is IncarnaController incarna && incarna.IsEmpowered) parts.Add(Strings.Get("piece.empowered"));
            }
            else if (piece is TokenController token)
            {
                if (token.IsFaceDown) parts.Add(Strings.Get("piece.face_down"));
                else if (token.NumberValue.HasValue) parts.Add(token.NumberValue.Value.ToString());
                if (token.IsMarked) parts.Add(Strings.Get("piece.marked"));
            }
            return string.Join(", ", parts);
        }

        public static string Counted(int count, string noun, string state = null)
        {
            string key = "piece." + noun + (count == 1 ? "" : ".many");
            string name = Strings.Has(key) ? Strings.Get(key) : Strings.Has("piece." + noun) ? Strings.Get("piece." + noun) : noun;
            string text = count + " " + name;
            return string.IsNullOrEmpty(state) ? text : text + " " + state;
        }

        /// <summary>One piece by itself: "town at 1 health".</summary>
        public static string Name(PieceController piece)
        {
            string noun = Noun(piece), state = State(piece);
            string name = Strings.Has("piece." + noun) ? Strings.Get("piece." + noun) : noun;
            return state.Length > 0 ? name + " " + state : name;
        }

        public static List<PieceGroup> Groups(IEnumerable<PieceController> pieces)
        {
            var groups = new List<PieceGroup>();
            foreach (var piece in pieces)
            {
                // Strife sits on the invader it troubles, and is read with it.
                if (piece is TokenController token && token.TokenType == TokenType.Strife && token.OwnerLocationController is IslandLocationController == false) continue;
                string noun = Noun(piece), state = State(piece);
                var group = groups.FirstOrDefault(g => g.Noun == noun && g.State == state);
                if (group == null) groups.Add(group = new PieceGroup { Noun = noun, State = state });
                group.Pieces.Add(piece);
            }
            return groups.OrderBy(g => Rank(g.Noun)).ThenBy(g => g.State.Length).ToList();
        }

        private static int Rank(string noun)
        {
            int i = System.Array.IndexOf(Order, noun);
            return i < 0 ? Order.Length : i;
        }

        public static string List(IEnumerable<PieceController> pieces)
        {
            string text = string.Join(", ", Groups(pieces).Select(g => g.Label));
            return text.Length > 0 ? text : null;
        }

        public static bool IsInvader(PieceController piece)
            => piece is IslandPieceController p && p.IslandPieceType != IslandPieceType.Dahan;
    }
}
