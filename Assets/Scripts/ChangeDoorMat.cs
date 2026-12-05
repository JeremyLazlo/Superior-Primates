using UnityEngine;

public class ChangeDoorMat : MonoBehaviour
{
    public Material unlockMat;
    private MeshRenderer doorRenderer;

    public void Start()
    {
        doorRenderer = GetComponent<MeshRenderer>();
    }

    public void changeToUnlock()
    {
        if(!doorRenderer)
        {
            Debug.Log("No renderer");
            doorRenderer = GetComponent<MeshRenderer>();
        }
            
        if(unlockMat && doorRenderer)
        {
            Debug.Log("Changing");
            doorRenderer.material = unlockMat;
        }
    }
}
