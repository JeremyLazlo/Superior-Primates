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
            doorRenderer = GetComponent<MeshRenderer>();
        }
            
        if(unlockMat && doorRenderer)
        {
            doorRenderer.material = unlockMat;
        }
    }
}
