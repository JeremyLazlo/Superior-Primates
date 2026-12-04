using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using UnityEngine.TextCore.Text;

//Responsible for generating the entire map
public class MapGenerator : MonoBehaviour
{
    public int numberOfLevelsGenerated = 4;
    public int levelsPreloaded = 4;
    public SeedGenerator seedGen;
    private LevelPlacer levelGen;
    private int seed;
    private Queue<int> levelsToMake = new Queue<int>();
    //private Queue<GameObject> levelsPlaced = new Queue<GameObject>();   //In case unloading is needed

    //Get number of levels to generate
    void Start()
    {
        levelGen = this.GetComponent<LevelPlacer>();
        //seedGen.setSeed(4095);
        //seed = seedGen.getSeed();
        seed = seedGen.generateNewSeed();
        if(numberOfLevelsGenerated <= 0)
        {
            //Invalid input for numberOfLevelsGenerated; use default value
            Debug.LogWarning("Invalid number of levels to be generated, using 4");
            numberOfLevelsGenerated = 4;
        }
        if(levelsPreloaded < 4)
        {
            //Invalid input for levelsPreloaded; use default value
            levelsPreloaded = 4;
        }
        GenerateLevels(levelsPreloaded);
        spawnAtStart(); //teleport player to start
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    // Create queue of level indexes to generate
    void initLevelsToMake()
    {
        int levelListLen = levelGen.getNumLevels();

        for(int i=0; i<numberOfLevelsGenerated; i++)
        {
            levelsToMake.Enqueue(Random.Range(0, levelListLen));
        }
    }

    // Initial placement of levels in world
    void GenerateLevels(int numLevels)
    {
        
        Debug.Log("Using seed " + seed);
        Random.InitState(seed);
        int levelIndex = 0; //index for levelList
        initLevelsToMake();
        Vector3 endPos = levelGen.spawnStart();  //spawn intro room
        Debug.Log(endPos);

        //Generate levels using ids from queue
        for(int i=0; i<levelsPreloaded; i++)
        {
            if(levelsToMake.Count == 0)
            {
                break;
            }
            levelIndex = levelsToMake.Dequeue();
            //Debug.Log("Level index " + levelIndex);
            GameObject levelGenerated = levelGen.spawnLevel(levelIndex);
        }
        Debug.Log(endPos);
        levelGen.spawnEnd();
    }

    //teleports player to starting point of Intro Rooms
    void spawnAtStart()
    {
        GameObject player = GameObject.Find("Player");
        CharacterController controller = player.GetComponent<CharacterController>();
        controller.enabled = false;
        player.transform.position = levelGen.getSpawnLocation() + new Vector3(0, 1.75f, 0);
        controller.enabled = true;
    }
}
