using TMPro;
using UnityEngine;

public class UpdateRoomNumber : MonoBehaviour
{
    private TMP_Text textMesh;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //Update room number class and update the displayed number
        textMesh = GetComponent<TMP_Text>();
        textMesh.text = RoomNumbers.getRoomNumber().ToString();
        RoomNumbers.numberUp();
    }

    // Update is called once per frame
    void Update()
    {
        
    }
}
