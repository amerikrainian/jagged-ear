using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.Engine;
using Handelabra.SpiritIsland.Engine.Controller;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Strings;
using JaggedEar.Module.Interop;
using JaggedEar.Module.Table;

namespace JaggedEar.Module.Decisions
{
    /// <summary>What a piece that can count as several kinds counts as: a row per piece and kind, Enter
    /// turning it on or off.</summary>
    internal sealed class PieceTypesDecision : Decision
    {
        private ChoosePieceTypesForPiecesActivation A => (ChoosePieceTypesForPiecesActivation)Activation;
        private ChoosePieceTypesForPiecesActivationView V => (ChoosePieceTypesForPiecesActivationView)View;

        public override string Prompt => base.Prompt ?? Strings.Get("decision.piece_types");

        public override IEnumerable<Choice> Choices()
        {
            foreach (var piece in V._selectedTypes.Keys.ToList())
            {
                var possible = A.PotentialPieceTypes;
                foreach (var type in possible.PieceTypes.Where(t => t != PieceType.Token && t != PieceType.IslandPiece))
                    yield return Row(piece, type.ToString().ToLowerInvariant(), () => V._selectedTypes[piece].PieceTypes.Contains(type), on => V.ToggleTokenType(piece, type, null, null, on));
                foreach (var type in possible.TokenTypes)
                    yield return Row(piece, type.ToString().ToLowerInvariant(), () => V._selectedTypes[piece].TokenTypes.Contains(type), on => V.ToggleTokenType(piece, null, type, null, on));
                foreach (var type in possible.IslandPieceTypes)
                    yield return Row(piece, type.ToString().ToLowerInvariant(), () => V._selectedTypes[piece].IslandPieceTypes.Contains(type), on => V.ToggleTokenType(piece, null, null, type, on));
            }
        }

        private static Choice Row(PieceController piece, string noun, System.Func<bool> on, System.Action<bool> set) => new Choice
        {
            Id = piece.Identifier + ":" + noun,
            Subject = piece,
            Land = piece.NativeOwnerIslandLocation,
            Label = () => Strings.F("decision.counts_as", At(Pieces.Name(piece), piece.NativeOwnerIslandLocation, piece), Strings.Has("piece." + noun) ? Strings.Get("piece." + noun) : noun),
            State = () => on() ? Strings.StateOn : Strings.StateOff, Toggles = true,
            Take = () => set(!on()),
        };

        public override IEnumerable<Choice> Buttons()
        {
            yield return Choice.Button("finish", () => Strings.Get("decision.finish"), () => V.ConfirmButton.Button.onClick.Invoke());
        }
    }

    /// <summary>Where a new board joins the island: each side of the board it goes beside, and each way
    /// round it can lie there.</summary>
    internal sealed class AddBoardDecision : Decision
    {
        private AddNewBoardActivation A => (AddNewBoardActivation)Activation;

        public override IEnumerable<Choice> Choices()
        {
            foreach (var board in Live.View.IslandView.IslandBoardParent.GetComponentsInChildren<IslandBoardView>())
            {
                if (board._newBoardSideOptions == null) continue;
                foreach (string side in board._newBoardSideOptions.Distinct())
                {
                    var b = board;
                    string s = side, existing = board.name.Substring(board.name.IndexOf('-') + 1);
                    yield return new Choice
                    {
                        Id = b.name + ":" + s,
                        Label = () => Strings.F("board.join", Setup.Boards.Side(s), Setup.Boards.Side(existing)),
                        Take = () => { b._newBoardCurrentSide = s; b.LandViews[0].Clicked(); },
                    };
                }
            }
        }
    }
}
