using UnityEngine;
using TMPro;
using System;

public class KeyNumDisplay : MonoBehaviour
{
    private TMP_Text textMesh;
    private LockedDoor parentDoor;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        textMesh = GetComponent<TMP_Text>();
        parentDoor = GetComponentInParent<LockedDoor>();
        updateNumDisplay();
    }

    public void updateNumDisplay()
    {
        if(!textMesh || !parentDoor)
            return;
        textMesh.text = parentDoor.numKeys.ToString();
    }
}
