using System.Collections.Generic;
using UnityEngine;

//Attach to GameObject containing the item pickups on the floor (this excludes keys, guns, etc.)
//Attaching to anything else will cause unexpected behavior. You have been warned.
public class ItemRandomizer : MonoBehaviour
{
    public SeedGenerator seedGen;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        int numItems = transform.childCount;
        int numToDelete = Scarcity(numItems);

        //disable multiple items per room
        List<int> indexList = new List<int>();
        int numHidden = 0;
        int index = 0;
        while(numHidden < numToDelete)
        {
            do
            {
                index = Random.Range(0, numItems);               
            } while (indexList.Contains(index));
            //Hide item
            transform.GetChild(index).gameObject.SetActive(false);
            indexList.Add(index);
            numHidden++;
        }
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    //Returns the number of pickups to remove
    private int Scarcity(int numItems)
    {
        //return Random.Range(numItems/2, numItems);
        return Random.Range(numItems/4, numItems-1);
    }
}
