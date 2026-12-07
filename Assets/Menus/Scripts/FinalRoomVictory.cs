using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class FinalRoomVictory : MonoBehaviour
{
    [SerializeField] private string title = "Freedom";
    [SerializeField, TextArea(3, 8)] private string message;

    private int remainingEnemies;

    private void Awake()
    {
        // Count this room's enemies even if they later chase the player outside.
        foreach (Enemy enemy in GetComponentsInChildren<Enemy>())
        {
            remainingEnemies++;
            enemy.Died += OnEnemyDied;
        }
    }

    private void OnEnemyDied()
    {
        if (--remainingEnemies == 0)
            StartCoroutine(ShowEnding());
    }

    private IEnumerator ShowEnding()
    {
        // Let Unity remove the last enemy and wait for any open menu to close.
        yield return null;
        while (Time.timeScale == 0f || PauseMenu.IsGameplayFrozen)
            yield return null;

        DialoguePopup.ShowVictory(message, title, PlayAgain);
    }

    private void PlayAgain()
    {
        DialoguePopup.ForgetShownPopups();
        RoomNumbers.Reset();
        if (DifficultyManager.Instance != null)
            DifficultyManager.Instance.ResetForNewRun();

        SceneManager.LoadScene(gameObject.scene.buildIndex);
    }
}
