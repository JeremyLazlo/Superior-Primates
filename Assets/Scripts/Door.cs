using Unity.AI.Navigation;
using UnityEngine;

public class Door : MonoBehaviour
{

    public Animator doorAnim;
    public AudioClip openSound;                 // Sound: played when the door starts opening
    [Range(0f, 1f)] public float openVolume = 0.5f;

    void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player") && !(doorAnim.GetCurrentAnimatorStateInfo(0).IsName("DoorOpen")))
        {
            //Open door
            doorAnim.SetTrigger("OpenDoor");

            // Sound: plays at the door so it gets quieter as you walk away
            if (openSound != null)
                AudioSource.PlayClipAtPoint(openSound, transform.position, openVolume);
        }
    }
}