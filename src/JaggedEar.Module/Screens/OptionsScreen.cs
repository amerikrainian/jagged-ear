using System;
using System.Collections.Generic;
using System.Linq;
using Handelabra.SpiritIsland.View;
using JaggedEar.Core.Graph;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using JaggedEar.Module.Interop;
using JaggedEar.Module.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Screen = JaggedEar.Core.Screens.Screen;

namespace JaggedEar.Module.Screens
{
    /// <summary>The game's options, by what they are about. What the game draws as a value between two
    /// arrows is one control here, Left and Right turning it.</summary>
    internal sealed class OptionsScreen : Screen
    {
        private static OptionsViewController V => Views.Get<OptionsViewController>();

        public override string Key => "options";
        public override string ScreenName => Strings.Get("screen.options");
        public override int Layer => 20;
        public override bool Exclusive => true;
        public override bool IsActive() => V != null;

        private readonly HashSet<Component> _used = new HashSet<Component>();

        public override void Build(GraphBuilder b)
        {
            var view = V;
            _used.Clear();
            var all = view.gameObject.scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Selectable>()).ToList();

            Begin(b, "options.sound");
            Slide(b, all, "Effects Volume Slider");
            Slide(b, all, "Music Volume Slider");
            b.PopContext();

            Begin(b, "options.game");
            Tick(b, all, "New Game Story Checkbox");
            var level = Named(all, "Menu Button");
            if (level != null) Add(b, level, With(GameNodes.Button((Button)level, () => Strings.F("options.pair", Strings.Get("options.experience"), view.ExperienceLevelButtonLabel.Content())),
                GameNodes.TooltipPart(() => view.ExperienceLevelDescriptionLabel.Content())));
            Tick(b, all, "Event Section Prompt Checkbox");
            b.PopContext();

            Begin(b, "options.animation");
            Slide(b, all, "Animation Speed Slider");
            Slide(b, all, "Card Display Slider");
            Tick(b, all, "Enable Animations Checkbox");
            Tick(b, all, "Zoom Checkbox");
            b.PopContext();

            Begin(b, "options.display");
            Turn(b, all, "Graphics Level", "Reduce Button", "Increase Button", "Quality Label");
            Turn(b, all, "Resolution", "Prev Button", "Next Button", "Resolution Label");
            Tick(b, all, "Full Screen Checkbox");
            Playmat(b, view.BackgroundDropdown);
            foreach (var style in view.BoardStyleToggles.Where(GameNodes.IsShown))
            {
                var toggle = style;
                _used.Add(toggle);
                b.AddItem(Id(toggle), GameNodes.Radio(toggle, () => Strings.F("options.pair", Strings.Get("options.board_style"), GameNodes.LabelOf(toggle))));
            }
            // Whatever a later version adds.
            foreach (var other in all.Where(s => !_used.Contains(s) && !(s is Scrollbar) && s.name != "Blocking Image" && s.name != "Quit Button")) Add(b, other, WidgetNodes.For(other));
            b.PopContext();

            b.BeginStop("close");
            b.AddItem(ControlId.Structural("options:close"), GameNodes.Button(() => Strings.ModClose, FocusMode.PressBack));
        }

        private static void Begin(GraphBuilder b, string key) => b.BeginStop(key).PushContext(Strings.Get(key), positions: false);

        private static ControlId Id(Component c) => ControlId.Structural("options:" + c.name + ":" + c.GetInstanceID());

        private static Selectable Named(IEnumerable<Selectable> all, string name) => all.FirstOrDefault(s => s.name == name);

        private void Add(GraphBuilder b, Selectable widget, NodeVtable vt)
        {
            _used.Add(widget);
            b.AddItem(Id(widget), vt);
        }

        private static NodeVtable With(NodeVtable vt, NodeAnnouncement more)
        {
            vt.Announcements = vt.Announcements.Concat(new[] { more }).ToList();
            return vt;
        }

        private void Tick(GraphBuilder b, List<Selectable> all, string name)
        {
            if (Named(all, name) is Toggle toggle) Add(b, toggle, GameNodes.Toggle(toggle));
        }

        // A slider with its ends named says which way it goes: "Slow to Fast".
        private void Slide(GraphBuilder b, List<Selectable> all, string name)
        {
            if (!(Named(all, name) is Slider slider)) return;
            var texts = slider.GetComponentsInChildren<TMP_Text>();
            string left = Text(texts, "Left Label"), right = Text(texts, "Right Label");
            Add(b, slider, With(GameNodes.Slider(slider, () => GameNodes.LabelOf(slider), () => Mathf.RoundToInt(slider.normalizedValue * 100) + "%"), GameNodes.TooltipPart(() => left != null && right != null ? Strings.F("options.ends", left, right) : null)));
        }

        // The ends the volume sliders leave unnamed keep the prefab's own words.
        private static string Text(IEnumerable<TMP_Text> texts, string name)
        {
            string text = texts.FirstOrDefault(t => t.name == name)?.Content();
            return string.IsNullOrWhiteSpace(text) || text == name ? null : text;
        }

        private void Turn(GraphBuilder b, List<Selectable> all, string label, string less, string more, string value)
        {
            var down = Named(all, less) as Button;
            var up = Named(all, more) as Button;
            if (down == null || up == null) return;
            var text = down.transform.parent.GetComponentsInChildren<TMP_Text>().FirstOrDefault(t => t.name == value);
            _used.Add(up);
            Add(b, down, new NodeVtable
            {
                ControlType = ControlTypes.Slider,
                Announcements = new[] { GameNodes.LabelPart(() => label), new NodeAnnouncement(() => text.Content(), live: true, kind: AnnouncementKinds.Value) },
                SearchText = () => label,
                OnAdjust = (sign, large) => { var press = sign > 0 ? up : down; if (press.interactable) press.onClick.Invoke(); },
            });
        }

        // The game's list shows pictures alone; their names are the pictures'.
        private void Playmat(GraphBuilder b, TMP_Dropdown dropdown)
        {
            if (!GameNodes.IsShown(dropdown)) return;
            Func<int, string> name = i =>
            {
                string id = i == 0 ? null : DLCHelper.AllUsableBackgroundIdentifiers.ElementAtOrDefault(i - 1);
                return id == null ? Strings.Get("options.default") : Core.Speech.SpriteName(id);
            };
            Add(b, dropdown, new NodeVtable
            {
                ControlType = ControlTypes.ComboBox,
                Announcements = new[] { GameNodes.LabelPart(() => Strings.Get("options.playmat")), new NodeAnnouncement(() => name(dropdown.value), live: true, kind: AnnouncementKinds.Value) },
                SearchText = () => Strings.Get("options.playmat"),
                OnActivate = () => Core.Screens.ChoiceSubmenuScreen.Open(Strings.Get("options.playmat"),
                    dropdown.options.Select((o, i) => new Core.Screens.ChoiceOption(name(i), () => dropdown.value = i)).ToList(), dropdown.value, speakTitle: false),
            });
        }

        public override IEnumerable<ElementAction> GetActions()
        {
            yield return new ElementAction(ActionIds.Back, Strings.Get("bind.ui.back"), _ => FocusMode.PressBack());
        }
    }
}
