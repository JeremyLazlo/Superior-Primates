using UnityEngine;

public static class RoomNumbers
{
    private static int roomNumber = 0;

    public static void Reset()
    {
        roomNumber = 0;
    }

    public static void numberUp()
    {
        roomNumber++;
    }

    public static int getRoomNumber()
    {
        return roomNumber;
    }
}
