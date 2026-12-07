using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// The rows of the Controls page. Edit the Controls asset (Assets/Menus/Controls.asset) to change the page.
// Nothing here rebinds anything: the keys are read straight from Keyboard/Mouse in the gameplay scripts,
// so when a key changes in a script, update its row here too.
[CreateAssetMenu(fileName = "Controls", menuName = "Menus/Controls")]
public class ControlsData : ScriptableObject
{
    public enum MouseInput { None, Move, LeftButton, RightButton, Wheel, LeftOrRightButton }

    [System.Serializable]
    public class Row
    {
        [Tooltip("What the player does, e.g. Reload.")]
        public string action;

        [Tooltip("Keys by physical position (the same Key values the scripts read). " +
                 "The page shows the name the player's keyboard layout gives each key.")]
        public List<Key> keys = new List<Key>();

        public MouseInput mouse;

        [Tooltip("Optional, shown after the keys, e.g. hold.")]
        public string note;
    }

    [System.Serializable]
    public class Section
    {
        [Tooltip("e.g. Playing, Inventory, Menus")]
        public string heading;
        public List<Row> rows = new List<Row>();
    }

    public List<Section> sections = new List<Section>();
}
