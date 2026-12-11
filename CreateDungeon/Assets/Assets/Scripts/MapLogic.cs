using UnityEngine;

public class MapLogic : MonoBehaviour
{

    private enum E_MapType
    {
        None = 0,
        Space,
        Wall,
    }

    [SerializeField]
    private const int MapX = 32;
    [SerializeField]
    private const int MapY = 32;
    private E_MapType[,] _map = new E_MapType[MapY, MapX];
    [SerializeField]
    private GameObject _prefabMapChip;
    [SerializeField]
    private GameObject _prefabSpaceMapChip;
    private const int MinRoomX = 2;
    private const int MaxRoomX = 8;
    private const int MinRoomY = 2;
    private const int MaxRoomY = 8;


    // 1.マップ全体の配列を作成
    // 2.マップ全体を区画に分ける
    // 区画 -> 1つの部屋が作られる範囲
    // 3.区画毎に部屋(2*2)を生成する
    // 4.部屋の中で壁に隣接していない要素から道を伸ばす
    // 5.次に進む階段、アイテムを配置する

    private void Start()
    {
        MapClearAll();

        // 分ける数
        int snX = GetNumberOfSeparate(MinRoomX, MapX);
        int snY = GetNumberOfSeparate(MinRoomY, MapY);

        int roomIndexX = 0;
        int roomIndexY = 0;
        int biggestY = MinRoomY;
        for (int y = 0; y < snY; y++)
        {
            for (int x = 0; x < snX; x++)
            {
                MakeRoom(ref roomIndexX, ref roomIndexY, ref biggestY);

                roomIndexX += MinRoomX + 2;
            }
            roomIndexX = 0;
            roomIndexY += biggestY + 2;
            biggestY = MinRoomY;
        }

        MapNone2Wall();
    }

    private void MapClearAll()
    {
        for(int y = 0; y < MapY; y++)
        {
            for(int x = 0; x < MapX; x++)
            {
                _map[y, x] = E_MapType.None;
            }
        }
    }

    private void MapNone2Wall()
    {
        for(int y = 0; y < MapY; y++)
        {
            for(int x = 0; x < MapY; x++)
            {
                if(_map[y, x] != E_MapType.None) continue;

                MakeMapChip(x, y, E_MapType.Wall);
            }
        }
    }

    // 2 x 2 部屋
    // ■■■■
    // ■  ■
    // ■  ■
    // ■■■■
    private void MakeRoom(ref int startX, ref int startY, ref int biggestY)
    {
        int roomSizeX = UnityEngine.Random.Range(MinRoomX, MaxRoomX);
        int roomSizeY = UnityEngine.Random.Range(MinRoomY, MaxRoomY);

        if (startX + roomSizeX > MapX - 2 ) return;
        if (startY + roomSizeY > MapY - 2) return;

        if (roomSizeY > biggestY) biggestY = roomSizeY;
        for (int y = 0; y < roomSizeY + 2; y++)
        {
            for (int x = 0; x < roomSizeX + 2; x++)
            {
                bool isWall = x==0 || y==0 || x == roomSizeX + 1 || y == roomSizeY + 1;

                if (isWall)
                {
                    MakeMapChip(x + startX, y + startY, E_MapType.Wall);
                    _map[y + startY, x + startX] = E_MapType.Wall;
                }
                else
                {
                    MakeMapChip(x + startX, y + startY, E_MapType.Space);
                    _map[y + startY, x + startX] = E_MapType.Space;
                }
            }
        }
        startX += roomSizeX - 2;
    }

    private void MakeMapChip(int x, int y, E_MapType type)
    {
        GameObject prefab = null;
        switch (type)
        {
            case E_MapType.Space:
                prefab = _prefabSpaceMapChip;
                break;
            case E_MapType.Wall:
                prefab = _prefabMapChip;
                break;
        }
        Instantiate(prefab, new Vector3(x, y, 0), Quaternion.identity);
    }

    private int GetNumberOfSeparate(int numBlock, int mapSpace)
    {
        return mapSpace / (numBlock + 2);
    }
}
