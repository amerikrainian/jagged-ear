using JaggedEar.Core.Graph;
using JaggedEar.Core.Strings;
using JaggedEar.Core.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace JaggedEar.Module.UI
{
    /// <summary>The node for a walked widget or text, by what it is.</summary>
    internal static class WidgetNodes
    {
        public static NodeVtable For(Component c)
        {
            switch (c)
            {
                case Toggle toggle: return toggle.group != null ? GameNodes.Radio(toggle) : GameNodes.Toggle(toggle);
                case Slider slider: return GameNodes.Slider(slider, () => GameNodes.LabelOf(slider));
                case TMP_Dropdown dropdown: return GameNodes.Dropdown(dropdown, () => GameNodes.RowLabel(dropdown));
                case TMP_InputField field: return Field(field);
                case Button button: return GameNodes.Button(button);
                case TMP_Text text: return GameNodes.Text(() => text.Content());
                default: return GameNodes.Text(() => GameNodes.LabelOf(c));
            }
        }

        private static NodeVtable Field(TMP_InputField field) => new NodeVtable
        {
            ControlType = ControlTypes.Edit,
            Announcements = new[]
            {
                GameNodes.LabelPart(() => field.placeholder is TMP_Text hint ? hint.Content() : null),
                new NodeAnnouncement(() => string.IsNullOrEmpty(field.text) ? Strings.ValueBlank : field.text, kind: AnnouncementKinds.Value),
            },
            OnActivate = () => TextEdit.Begin(field, announce: true),
        };
    }
}
