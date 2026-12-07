using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class ControlsMenu : MonoBehaviour
{
    [SerializeField] private ControlsData controls;

    [Tooltip("The first sections of the Controls asset go here (see Left Column Sections).")]
    [SerializeField] private TMP_Text leftColumn;

    [Tooltip("The remaining sections go here.")]
    [SerializeField] private TMP_Text rightColumn;

    [Tooltip("How many sections, from the top of the Controls asset, go in the left column. The rest go on the right.")]
    [SerializeField] private int leftColumnSections = 1;

    [Header("Look")]
    [SerializeField] private Color headingColor = new Color(0.8f, 0.18f, 0.16f);
    [SerializeField] private Color keyColor = new Color(0.58f, 0.56f, 0.52f);

    [Tooltip("Font size of the key names. The action names use the column text's own size.")]
    [SerializeField] private float keySize = 28f;

    [Tooltip("Space between the longest action name in a column and its keys, in canvas pixels.")]
    [SerializeField] private float keyGap = 48f;

    [Tooltip("Distance from one row to the next, in canvas pixels.")]
    [SerializeField] private float rowHeight = 50f;

    [Tooltip("The Options menu that opened this page. OptionsMenu fills this in when it makes the copy.")]
    [SerializeField] private OptionsMenu owner;

    // Makes the copy of the Controls prefab that the menu actually shows, next to Options (like OptionsMenu.CreateIfPrefab)
    public static ControlsMenu CreateIfPrefab(ControlsMenu page, Transform parent, OptionsMenu owner)
    {
        if (page == null)
        {
            return null;
        }

        if (page.gameObject.scene.IsValid())
        {
            if (page.owner == null)
            {
                page.owner = owner; // a page already placed in the scene
            }
            return page;
        }

        ControlsMenu instance = Instantiate(page, parent, false);
        instance.name = page.name;
        instance.owner = owner;
        instance.gameObject.SetActive(false);
        return instance;
    }

    // Rebuilt every time the page opens, so a keyboard layout change shows up the next time it's opened
    private void OnEnable()
    {
        Rebuild();
    }

    // Back button: returns to Options
    public void Back()
    {
        if (owner != null)
        {
            owner.Back();
        }
        else
        {
            gameObject.SetActive(false);
        }
    }

    // Right-click the component > Rebuild Controls Text to preview the page in the editor
    [ContextMenu("Rebuild Controls Text")]
    public void Rebuild()
    {
        if (controls == null || controls.sections == null)
        {
            SetText(leftColumn, "Drag a Controls asset into Controls Menu > Controls.");
            SetText(rightColumn, "");
            return;
        }

        int split = Mathf.Clamp(leftColumnSections, 0, controls.sections.Count);
        SetText(leftColumn, BuildColumn(leftColumn, controls.sections, 0, split));
        SetText(rightColumn, BuildColumn(rightColumn, controls.sections, split, controls.sections.Count));
    }

    private string BuildColumn(TMP_Text column, List<ControlsData.Section> sections, int from, int to)
    {
        if (column == null)
        {
            return "";
        }

        // The keys line up just after the longest action name in this column
        float widest = 0f;
        for (int s = from; s < to; s++)
        {
            if (sections[s] == null || sections[s].rows == null)
            {
                continue;
            }

            foreach (ControlsData.Row row in sections[s].rows)
            {
                if (row != null)
                {
                    widest = Mathf.Max(widest, column.GetPreferredValues(row.action ?? "").x);
                }
            }
        }
        string keyColumn = Px(widest + keyGap);

        string heading = "#" + ColorUtility.ToHtmlStringRGB(headingColor);
        string muted = "#" + ColorUtility.ToHtmlStringRGB(keyColor);
        StringBuilder text = new StringBuilder();
        text.Append("<line-height=").Append(Px(rowHeight)).Append('>');

        bool firstSection = true;
        for (int s = from; s < to; s++)
        {
            ControlsData.Section section = sections[s];
            if (section == null)
            {
                continue;
            }

            if (!firstSection)
            {
                text.Append('\n'); // a blank row between sections
            }
            firstSection = false;

            // Same heading style as the credits
            text.Append("<size=75%><color=").Append(heading).Append("><cspace=0.3em>")
                .Append((section.heading ?? "").ToUpperInvariant()).Append("</cspace></color></size>\n");

            if (section.rows == null)
            {
                continue;
            }

            foreach (ControlsData.Row row in section.rows)
            {
                if (row == null)
                {
                    continue;
                }

                // Action name in the column's own style, then the keys smaller and muted.
                // cspace -0.02em takes the column's character spacing of 6 down to the value labels' 4.
                text.Append(row.action)
                    .Append("<pos=").Append(keyColumn).Append("><color=").Append(muted).Append("><size=")
                    .Append(Px(keySize)).Append("><cspace=-0.02em>")
                    .Append(InputLabel(row))
                    .Append("</cspace></size></color>\n");
            }
        }

        return text.ToString().TrimEnd('\n');
    }

    // e.g. "W A S D", "1-2", "Right Mouse (hold)", "R (while dragging)"
    private static string InputLabel(ControlsData.Row row)
    {
        string keys = KeysLabel(row.keys);
        string mouse = MouseLabel(row.mouse);

        string label = keys;
        if (mouse.Length > 0)
        {
            label = label.Length > 0 ? label + " / " + mouse : mouse;
        }

        if (!string.IsNullOrEmpty(row.note))
        {
            label += " (" + row.note + ")";
        }

        return label;
    }

    private static string KeysLabel(List<Key> keys)
    {
        if (keys == null || keys.Count == 0)
        {
            return "";
        }

        // Number keys in a run (1, 2, 3) read better as a range: 1-3
        if (keys.Count >= 2 && IsDigitRun(keys))
        {
            return KeyLabel(keys[0]) + "\u2013" + KeyLabel(keys[keys.Count - 1]);
        }

        List<string> names = new List<string>(keys.Count);
        foreach (Key key in keys)
        {
            names.Add(KeyLabel(key));
        }

        return string.Join(" ", names);
    }

    // The name of the key on the player's current keyboard layout (A shows as Q on AZERTY)
    private static string KeyLabel(Key key)
    {
        // The number row: on layouts like AZERTY these keys type symbols (&, e-acute, ...) without Shift,
        // but the digit is still printed on the key, so show the digit
        if (key >= Key.Digit1 && key <= Key.Digit9)
        {
            return ((int)(key - Key.Digit1) + 1).ToString(CultureInfo.InvariantCulture);
        }
        if (key == Key.Digit0)
        {
            return "0";
        }

        Keyboard keyboard = Keyboard.current;
        string name = keyboard != null && key != Key.None ? keyboard[key].displayName : null;
        return string.IsNullOrEmpty(name) ? key.ToString() : name;
    }

    // The mouse isn't affected by the keyboard layout, so these are fixed
    private static string MouseLabel(ControlsData.MouseInput input)
    {
        switch (input)
        {
            case ControlsData.MouseInput.Move: return "Mouse";
            case ControlsData.MouseInput.LeftButton: return "Left Mouse";
            case ControlsData.MouseInput.RightButton: return "Right Mouse";
            case ControlsData.MouseInput.Wheel: return "Mouse Wheel";
            case ControlsData.MouseInput.LeftOrRightButton: return "Left/Right Click";
            default: return "";
        }
    }

    private static bool IsDigitRun(List<Key> keys)
    {
        for (int i = 0; i < keys.Count; i++)
        {
            if (keys[i] != Key.Digit1 + i || keys[i] > Key.Digit9)
            {
                return false;
            }
        }
        return true;
    }

    // Rich text numbers must use a dot, whatever the player's language is
    private static string Px(float value)
    {
        return Mathf.Ceil(value).ToString(CultureInfo.InvariantCulture);
    }

    private static void SetText(TMP_Text column, string value)
    {
        if (column == null)
        {
            return;
        }

        // GetPreferredValues (used to measure the action names) parses the measured string into the text's own
        // buffers, and TMP skips setting text that hasn't changed, so clear it first to make the new text stick
        column.text = string.Empty;
        column.text = value;
    }
}
