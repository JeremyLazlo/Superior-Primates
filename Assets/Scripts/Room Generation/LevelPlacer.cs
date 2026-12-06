using System.Collections.Generic;
using UnityEngine;

//Responsible for generating levels
public class LevelPlacer : MonoBehaviour
{
    [SerializeField] private GameObject[] levelList;
    [SerializeField] private GameObject startingLevel;
    [SerializeField] private GameObject endingLevel;
    [SerializeField] private GameObject levelBeforeEnd;
    private Vector3 endPosition;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        //add default values in case of null
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    //get starting position for player to spawn
    public Vector3 getSpawnLocation()
    {
        Vector3 startPos = this.transform.position;
        Transform findSpawnPos = startingLevel.transform.GetChild(0); //start position at (13, 0, 2)
        return startPos + findSpawnPos.position;
    }

    //get number of levels in levelList
    public int getNumLevels()
    {
        return levelList.Length;
    }

    //get level prefab at index in levelList
    public GameObject getLevelInList(int index)
    {
        return levelList[index];
    }

    //loads intro area level
    //returns vector of end position of newly generated map
    public Vector3 spawnStart()
    {
        Vector3 startPos = this.transform.position;
        Quaternion levelRot = Quaternion.identity;
        Instantiate(startingLevel, startPos, levelRot);
        //Transform findStartPos = startingLevel.transform.GetChild(0); //start position at (13, 0, 2)
        Transform findEndPos = startingLevel.transform.GetChild(1); //end position of starting level is (35, 0, 44)
        endPosition = startPos + findEndPos.position;
        return endPosition;
    }

    //loads last level that requires keys
    public void spawnLevelBeforeEnd()
    {
        Quaternion levelRot = Quaternion.identity;
        Transform findStartPos = levelBeforeEnd.transform.GetChild(0);
        Transform findEndPos = levelBeforeEnd.transform.GetChild(1);
        Vector3 newLevelShift = -(findStartPos.position);

        GameObject generatedLevel = Instantiate(levelBeforeEnd, (endPosition + newLevelShift), levelRot);
        endPosition = endPosition + newLevelShift + findEndPos.position;
    }

    //loads the end level
    public void spawnEnd()
    {
        Quaternion levelRot = Quaternion.identity;
        Transform findStartPos = endingLevel.transform.GetChild(0);
        Vector3 newLevelShift = -(findStartPos.position);

        Instantiate(endingLevel, (endPosition + newLevelShift), levelRot);
        endPosition = endPosition + newLevelShift + endingLevel.transform.GetChild(1).position;
    }

    //loads all other levels
    //inputs: number of next level
    //returns reference to generated level
    public GameObject spawnLevel(int levelIndex)
    {
        Quaternion levelRot = Quaternion.identity;
        GameObject newLevel = levelList[levelIndex];
        Transform findStartPos = newLevel.transform.GetChild(0);
        Transform findEndPos = newLevel.transform.GetChild(1);
        Vector3 newLevelShift = -(findStartPos.position);

        GameObject generatedLevel = Instantiate(newLevel, (endPosition + newLevelShift), levelRot);
        endPosition = endPosition + newLevelShift + findEndPos.position;
        return generatedLevel;
        //add error check to make sure level has a start spot
        //generation spot = end pos of previous level - start spot of next level
    }
}
