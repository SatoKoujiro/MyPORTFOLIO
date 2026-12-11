using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(1000)]
public class DungeonConnectionAndPlayer : MonoBehaviour
{
    private const int MapX = 32;
    private const int MapY = 32;

    [SerializeField]
    private GameObject _prefabMapChip;
    [SerializeField]
    private GameObject _prefabSpaceMapChip;

    private readonly bool[,] _walkable = new bool[MapY, MapX];
    private readonly Dictionary<Vector2Int, List<GameObject>> _mapChips =
        new Dictionary<Vector2Int, List<GameObject>>();
    private GameObject _player;
    private Camera _mainCamera;

    private void Start()
    {
        if (_prefabMapChip == null || _prefabSpaceMapChip == null)
        {
            Debug.LogError("Map chip prefabs must be assigned.", this);
            return;
        }

        FindMapChips();
        ConnectSpaces();

        Vector2Int startPosition;
        if (!TryGetFirstSpace(out startPosition))
        {
            Debug.LogError("No walkable space was generated.", this);
            return;
        }

        CreatePlayer(startPosition);
        _mainCamera = Camera.main;
    }

    private void Update()
    {
        if (_player == null) return;

        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        Vector2Int direction = Vector2Int.zero;
        if (keyboard.wKey.wasPressedThisFrame)
        {
            direction = Vector2Int.up;
        }
        else if (keyboard.sKey.wasPressedThisFrame)
        {
            direction = Vector2Int.down;
        }
        else if (keyboard.aKey.wasPressedThisFrame)
        {
            direction = Vector2Int.left;
        }
        else if (keyboard.dKey.wasPressedThisFrame)
        {
            direction = Vector2Int.right;
        }

        if (direction == Vector2Int.zero) return;

        Vector2Int currentPosition = new Vector2Int(
            Mathf.RoundToInt(_player.transform.position.x),
            Mathf.RoundToInt(_player.transform.position.y));
        Vector2Int nextPosition = currentPosition + direction;

        if (IsInsideMap(nextPosition) && _walkable[nextPosition.y, nextPosition.x])
        {
            _player.transform.position = new Vector3(nextPosition.x, nextPosition.y, -1f);
        }
    }

    private void LateUpdate()
    {
        if (_mainCamera == null || _player == null) return;

        Vector3 cameraPosition = _mainCamera.transform.position;
        cameraPosition.x = _player.transform.position.x;
        cameraPosition.y = _player.transform.position.y;
        _mainCamera.transform.position = cameraPosition;
    }

    private void FindMapChips()
    {
        SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None);

        foreach (SpriteRenderer spriteRenderer in renderers)
        {
            string chipName = spriteRenderer.gameObject.name;
            bool isSpace = chipName.StartsWith(_prefabSpaceMapChip.name);
            bool isWall = chipName.StartsWith(_prefabMapChip.name);
            if (!isSpace && !isWall) continue;

            Vector3 position = spriteRenderer.transform.position;
            Vector2Int mapPosition = new Vector2Int(
                Mathf.RoundToInt(position.x),
                Mathf.RoundToInt(position.y));
            if (!IsInsideMap(mapPosition)) continue;

            List<GameObject> chips;
            if (!_mapChips.TryGetValue(mapPosition, out chips))
            {
                chips = new List<GameObject>();
                _mapChips.Add(mapPosition, chips);
            }

            chips.Add(spriteRenderer.gameObject);
            if (isSpace)
            {
                _walkable[mapPosition.y, mapPosition.x] = true;
            }
        }
    }

    private void ConnectSpaces()
    {
        int spaceCount = CountSpaces();
        if (spaceCount == 0) return;

        Vector2Int startPosition;
        TryGetFirstSpace(out startPosition);
        bool[,] reachable = FindReachableSpaces(startPosition, out int reachableCount);

        while (reachableCount < spaceCount)
        {
            Vector2Int connectedPosition = Vector2Int.zero;
            Vector2Int unconnectedPosition = Vector2Int.zero;
            int shortestDistance = int.MaxValue;

            for (int y = 0; y < MapY; y++)
            {
                for (int x = 0; x < MapX; x++)
                {
                    if (!reachable[y, x]) continue;

                    for (int targetY = 0; targetY < MapY; targetY++)
                    {
                        for (int targetX = 0; targetX < MapX; targetX++)
                        {
                            if (!_walkable[targetY, targetX] || reachable[targetY, targetX]) continue;

                            int distance = Mathf.Abs(targetX - x) + Mathf.Abs(targetY - y);
                            if (distance >= shortestDistance) continue;

                            shortestDistance = distance;
                            connectedPosition = new Vector2Int(x, y);
                            unconnectedPosition = new Vector2Int(targetX, targetY);
                        }
                    }
                }
            }

            if (shortestDistance == int.MaxValue)
            {
                Debug.LogError("Could not find a route to connect all spaces.", this);
                return;
            }

            CarveCorridor(connectedPosition, unconnectedPosition);
            reachable = FindReachableSpaces(startPosition, out reachableCount);
            spaceCount = CountSpaces();
        }
    }

    private bool[,] FindReachableSpaces(Vector2Int startPosition, out int reachableCount)
    {
        bool[,] reachable = new bool[MapY, MapX];
        Queue<Vector2Int> positions = new Queue<Vector2Int>();
        positions.Enqueue(startPosition);
        reachable[startPosition.y, startPosition.x] = true;
        reachableCount = 0;

        Vector2Int[] directions =
        {
            Vector2Int.up,
            Vector2Int.down,
            Vector2Int.left,
            Vector2Int.right,
        };

        while (positions.Count > 0)
        {
            Vector2Int position = positions.Dequeue();
            reachableCount++;

            foreach (Vector2Int direction in directions)
            {
                Vector2Int nextPosition = position + direction;
                if (!IsInsideMap(nextPosition)
                    || reachable[nextPosition.y, nextPosition.x]
                    || !_walkable[nextPosition.y, nextPosition.x])
                {
                    continue;
                }

                reachable[nextPosition.y, nextPosition.x] = true;
                positions.Enqueue(nextPosition);
            }
        }

        return reachable;
    }

    private void CarveCorridor(Vector2Int startPosition, Vector2Int endPosition)
    {
        Vector2Int position = startPosition;
        while (position.x != endPosition.x)
        {
            position.x += position.x < endPosition.x ? 1 : -1;
            MakeSpace(position);
        }

        while (position.y != endPosition.y)
        {
            position.y += position.y < endPosition.y ? 1 : -1;
            MakeSpace(position);
        }
    }

    private void MakeSpace(Vector2Int position)
    {
        if (_walkable[position.y, position.x]) return;

        List<GameObject> chips;
        if (_mapChips.TryGetValue(position, out chips))
        {
            foreach (GameObject chip in chips)
            {
                chip.SetActive(false);
            }
        }

        GameObject spaceChip = Instantiate(
            _prefabSpaceMapChip,
            new Vector3(position.x, position.y, 0f),
            Quaternion.identity);
        _mapChips[position] = new List<GameObject> { spaceChip };
        _walkable[position.y, position.x] = true;
    }

    private void CreatePlayer(Vector2Int startPosition)
    {
        _player = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        _player.name = "Player";
        _player.transform.position = new Vector3(startPosition.x, startPosition.y, -1f);
        _player.transform.localScale = Vector3.one * 0.65f;
        _player.GetComponent<Renderer>().material.color = Color.cyan;
        Destroy(_player.GetComponent<Collider>());
    }

    private bool TryGetFirstSpace(out Vector2Int position)
    {
        for (int y = 0; y < MapY; y++)
        {
            for (int x = 0; x < MapX; x++)
            {
                if (!_walkable[y, x]) continue;

                position = new Vector2Int(x, y);
                return true;
            }
        }

        position = Vector2Int.zero;
        return false;
    }

    private int CountSpaces()
    {
        int count = 0;
        for (int y = 0; y < MapY; y++)
        {
            for (int x = 0; x < MapX; x++)
            {
                if (_walkable[y, x]) count++;
            }
        }

        return count;
    }

    private bool IsInsideMap(Vector2Int position)
    {
        return position.x >= 0 && position.x < MapX
            && position.y >= 0 && position.y < MapY;
    }
}
