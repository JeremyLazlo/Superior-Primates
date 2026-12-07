using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Story messages and door rewards share a queue and freeze gameplay until dismissed.
// Story messages accept Continue, Space, Enter or Escape. Door rewards require a choice.
//
// Any script can open one:
//     DialoguePopup.Show("I need to find a way out of here.");
//     DialoguePopup.Show("It won't open. There has to be a key somewhere.", "Locked");   // with a heading
//     DialoguePopup.ShowOnce("first-key", "A key. Finally.");    // only the first time this play session
//
// Freezing goes through PauseMenu.FreezeGameplay, so a popup stops exactly what Escape stops, and closing it
// never starts the game again while the pause menu or another popup still has it frozen.
// Popups wait their turn, except death, which replaces any pending choices.
// Runs after PauseMenu, so the Escape that closes a popup has already been ignored by PauseMenu (the game is still
// frozen when it checks) instead of opening the pause menu the moment the popup closes.
[DefaultExecutionOrder(100)]
public class DialoguePopup : MonoBehaviour
{
    [Header("UI")]
    [Tooltip("Backdrop, text and button, shown while a popup is open. Should start disabled.")]
    [SerializeField] private GameObject popupPanel;

    [Tooltip("Heading above the message. Hidden for popups without a title.")]
    [SerializeField] private TMP_Text titleText;

    [Tooltip("Shown and hidden along with the title (the red line under it).")]
    [SerializeField] private GameObject titleLine;

    [SerializeField] private TMP_Text messageText;

    [Tooltip("Its On Click calls DialoguePopup.Continue.")]
    [SerializeField] private Button continueButton;

    [Header("Door upgrades")]
    [SerializeField] private GameObject upgradeChoices;
    [SerializeField] private Button firstUpgradeButton;

    [Header("Timing (real seconds, so it runs while the game is frozen)")]
    [SerializeField] private float fadeInTime = 0.4f;

    [Tooltip("Continue can't be pressed before this, so a click or key meant for the game doesn't skip the text.")]
    [SerializeField] private float continueDelay = 0.75f;

    [Header("Layout")]
    [Tooltip("Messages taller than this shrink to fit instead of running off the screen.")]
    [SerializeField] private float maxMessageHeight = 560f;

    private const float ButtonFadeTime = 0.25f;

    // True while a popup is on screen
    public static bool IsOpen => instance != null && instance.current != null;

    private static DialoguePopup instance;

    // IDs given to ShowOnce this play session. Kept when a level reloads, cleared when the game starts again.
    private static readonly HashSet<string> shownIds = new HashSet<string>();

    private enum Ending { None, Victory, Death }

    private class Message
    {
        public string text;
        public string title;
        public Ending ending;
        public Action onClosed;
        public Action[] upgrades;
    }

    private readonly Queue<Message> waiting = new Queue<Message>();
    private Message current;
    private float openedAt;
    private float messageFontSize;
    private CanvasGroup panelGroup;
    private CanvasGroup activeControls;
    private Button defaultButton;
    private TMP_Text continueLabel;
    private string originalButtonText;
    private bool isSetUp;
    private int continuedOnFrame = -1;


    // ---------------------------------------------------------------- for other scripts

    // Shows a popup with this message and an optional heading. onClosed (optional) runs after Continue is clicked.
    public static void Show(string message, string title = null, Action onClosed = null)
    {
        TryShow(new Message { text = message, title = title, onClosed = onClosed });
    }

    // Like Show, but only the first time it's asked for with this id during a play session,
    // so dying or restarting the level doesn't show it again. Returns true if it was shown.
    public static bool ShowOnce(string id, string message, string title = null, Action onClosed = null)
    {
        if (shownIds.Contains(id) || !TryShow(new Message { text = message, title = title, onClosed = onClosed }))
        {
            return false;
        }

        shownIds.Add(id);
        return true;
    }

    // Lets every ShowOnce popup (like the intro) show again, e.g. when starting a new game from the main menu
    public static void ForgetShownPopups()
    {
        shownIds.Clear();
    }

    public static void ShowVictory(string message, string title, Action playAgain)
    {
        TryShow(new Message { text = message, title = title, ending = Ending.Victory, onClosed = playAgain });
    }

    public static bool TryShowDeath(Action playAgain)
    {
        return TryShow(new Message { title = "You Died", ending = Ending.Death, onClosed = playAgain });
    }

    public static bool TryShowDoorUpgrade(Action increaseDamage, Action increaseHealth, Action expandInventory)
    {
        return TryShow(new Message
        {
            title = "Door unlocked",
            text = "Choose one upgrade.",
            upgrades = new[] { increaseDamage, increaseHealth, expandInventory }
        });
    }

    public void Continue()
    {
        if (current != null && current.upgrades == null && activeControls.interactable)
            Finish(current.onClosed);
    }

    // The three prefab buttons pass their index in the order above.
    public void ChooseUpgrade(int index)
    {
        if (current?.upgrades == null || !activeControls.interactable ||
            index < 0 || index >= current.upgrades.Length)
            return;

        Finish(current.upgrades[index]);
    }

    private void Finish(Action onClosed)
    {
        // A key and the button's own Submit can both fire in one frame: only the first counts,
        // so the next popup waiting isn't skipped
        if (current == null || continuedOnFrame == Time.frameCount)
        {
            return;
        }
        continuedOnFrame = Time.frameCount;

        current = null;

        if (waiting.Count > 0)
        {
            Open(waiting.Dequeue()); // gameplay stays frozen in between
        }
        else
        {
            Close();
        }

        onClosed?.Invoke();
    }


    // ---------------------------------------------------------------- showing and hiding

    private static bool TryShow(Message message)
    {
        if (instance == null)
        {
            instance = FindAnyObjectByType<DialoguePopup>(); // e.g. asked for before this popup's Awake ran
        }

        if (instance == null)
        {
            Debug.LogWarning("There's no DialoguePopup in this scene, so this popup wasn't shown: \"" + message.text + "\". " +
                             "Drag the DialoguePopup prefab (Assets/Menus/Prefabs) into the level.");
            return false;
        }

        if (message.upgrades != null && (instance.upgradeChoices == null || instance.firstUpgradeButton == null))
        {
            Debug.LogError("Assign the door upgrade choices on the DialoguePopup prefab.", instance);
            return false;
        }

        // A lethal hit can arrive in the same frame as another popup.
        if (instance.current?.ending == Ending.Death)
            return message.ending == Ending.Death;

        if (message.ending == Ending.Death)
            instance.waiting.Clear();
        else if (instance.current != null)
        {
            instance.waiting.Enqueue(message);
            return true;
        }

        instance.Open(message);
        return true;
    }

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
        }
        else if (instance != this)
        {
            Debug.LogWarning("There are two DialoguePopups in this scene. Using the one on '" + instance.name +
                             "'. Delete the one on '" + name + "'.", this);
        }

        SetUp();

        // Hidden until a popup is shown (unless another script's Awake already opened one)
        if (current == null && popupPanel != null)
        {
            popupPanel.SetActive(false);
        }
    }

    private void SetUp()
    {
        if (isSetUp)
        {
            return;
        }
        isSetUp = true;

        if (popupPanel == null || messageText == null || continueButton == null)
        {
            Debug.LogError("DialoguePopup is missing its Popup Panel, Message Text or Continue Button.", this);
        }

        // Fading is done with CanvasGroups, added here so the prefab doesn't need them
        if (popupPanel != null)
        {
            panelGroup = GetOrAddCanvasGroup(popupPanel);
        }
        if (messageText != null)
        {
            messageFontSize = messageText.fontSize;
        }
        if (continueButton != null)
        {
            continueLabel = continueButton.GetComponentInChildren<TMP_Text>(true);
            if (continueLabel != null)
                originalButtonText = continueLabel.text;
        }
    }

    private void Open(Message message)
    {
        SetUp();
        if (popupPanel == null)
        {
            return;
        }

        bool alreadyShowing = popupPanel.activeSelf; // one popup straight after another: no fade, no flicker
        current = message;
        openedAt = Time.unscaledTime;

        PauseMenu.FreezeGameplay(this); // already held if this popup follows another

        popupPanel.SetActive(true);
        bool choosingUpgrade = message.upgrades != null;
        if (continueLabel != null)
            continueLabel.text = message.ending != Ending.None ? "Play Again" : originalButtonText;
        if (message.ending == Ending.Death)
        {
            // The prefab normally forces capitals. Keep the requested casing until the scene reloads.
            if (titleText != null)
                titleText.fontStyle &= ~FontStyles.UpperCase;
            if (continueLabel != null)
                continueLabel.fontStyle &= ~FontStyles.UpperCase;
        }
        continueButton.gameObject.SetActive(!choosingUpgrade);
        if (upgradeChoices != null)
            upgradeChoices.SetActive(choosingUpgrade);

        defaultButton = choosingUpgrade ? firstUpgradeButton : continueButton;
        activeControls = GetOrAddCanvasGroup(choosingUpgrade ? upgradeChoices : continueButton.gameObject);
        activeControls.interactable = false;
        activeControls.alpha = 0f;
        ShowTitle(message.title);
        ShowMessage(message.text);

        if (panelGroup != null && !alreadyShowing)
        {
            panelGroup.alpha = fadeInTime > 0f ? 0f : 1f;
        }
    }

    private void Close()
    {
        GameObject selected = EventSystem.current?.currentSelectedGameObject;
        if (selected != null && selected.transform.IsChildOf(popupPanel.transform))
        {
            EventSystem.current.SetSelectedGameObject(null);
        }

        if (popupPanel != null)
        {
            popupPanel.SetActive(false);
        }

        PauseMenu.UnfreezeGameplay(this);
    }

    private void ShowTitle(string title)
    {
        bool hasTitle = !string.IsNullOrEmpty(title);

        if (titleText != null)
        {
            titleText.text = hasTitle ? title : string.Empty;
            titleText.gameObject.SetActive(hasTitle);
        }
        if (titleLine != null)
        {
            titleLine.SetActive(hasTitle);
        }
    }

    private void ShowMessage(string text)
    {
        if (messageText == null)
        {
            return;
        }
        text = text ?? string.Empty;

        messageText.gameObject.SetActive(text.Length > 0);
        messageText.enableAutoSizing = false;
        messageText.fontSize = messageFontSize;
        messageText.text = text;

        // Make the text box as tall as the message, and the layout group stacks the title and button around it.
        // A message too long for the screen shrinks to fit instead.
        RectTransform box = messageText.rectTransform;
        float height = messageText.GetPreferredValues(text, box.rect.width, 0f).y;
        if (height > maxMessageHeight)
        {
            height = maxMessageHeight;
            messageText.fontSizeMax = messageFontSize;
            messageText.enableAutoSizing = true;
        }
        box.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);

        if (box.parent is RectTransform layoutRoot)
        {
            LayoutRebuilder.ForceRebuildLayoutImmediate(layoutRoot);
        }
    }

    // Fade in the controls on unscaled time while gameplay is frozen.
    private void Update()
    {
        if (current == null)
        {
            return;
        }

        float shownFor = Time.unscaledTime - openedAt;

        if (panelGroup != null && panelGroup.alpha < 1f)
        {
            panelGroup.alpha = fadeInTime > 0f ? Mathf.Clamp01(shownFor / fadeInTime) : 1f;
        }

        if (shownFor < continueDelay)
        {
            return;
        }

        activeControls.alpha = Mathf.Clamp01((shownFor - continueDelay) / ButtonFadeTime);

        if (!activeControls.interactable)
        {
            activeControls.interactable = true;

            if (EventSystem.current != null)
            {
                EventSystem.current.SetSelectedGameObject(defaultButton.gameObject);
            }
        }

        // Escape can dismiss a story, but should never restart the game.
        if (current.upgrades == null && ContinueKeyPressed(current.ending == Ending.None))
        {
            Continue();
        }
    }

    private static bool ContinueKeyPressed(bool allowEscape)
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null &&
               (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                keyboard.numpadEnterKey.wasPressedThisFrame || (allowEscape && keyboard.escapeKey.wasPressedThisFrame));
    }

    private void OnEnable()
    {
        if (current != null)
        {
            PauseMenu.FreezeGameplay(this); // switched back on with a popup still open
        }
    }

    // Switched off or unloaded with a popup open: don't leave the game frozen
    private void OnDisable()
    {
        PauseMenu.UnfreezeGameplay(this);
    }

    private void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }

    private static CanvasGroup GetOrAddCanvasGroup(GameObject target)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        return group != null ? group : target.AddComponent<CanvasGroup>();
    }

    // Static fields survive between Play sessions when domain reload is turned off (Enter Play Mode Options),
    // so start every session with no popups marked as shown
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        instance = null;
        shownIds.Clear();
    }
}
