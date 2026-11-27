using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public class GuardVision : MonoBehaviour
{
    [SerializeField] private float viewDistance = 6f;
    [SerializeField] private float viewAngle = 70f;
    [SerializeField] private int rayCount = 40;
    [SerializeField] private Color viewColor = new Color(1f, 0.08f, 0.05f, 0.2f);

    private Mesh visionMesh;
    private MeshRenderer meshRenderer;
    private Vector3[] vertices;
    private LayerMask obstacleMask;
    private bool isReady;

    private void Awake()
    {
        visionMesh = new Mesh();
        visionMesh.name = "Guard vision area";
        visionMesh.MarkDynamic();
        GetComponent<MeshFilter>().sharedMesh = visionMesh;

        meshRenderer = GetComponent<MeshRenderer>();
        Shader spriteShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (spriteShader == null)
        {
            spriteShader = Shader.Find("Sprites/Default");
        }

        if (spriteShader == null)
        {
            Debug.LogError("警備員の視界表示に使うSpriteシェーダーが見つかりません。");
            enabled = false;
            return;
        }

        Material visionMaterial = new Material(spriteShader);
        visionMaterial.color = viewColor;
        meshRenderer.sharedMaterial = visionMaterial;
        meshRenderer.sortingOrder = 1;
    }

    private void LateUpdate()
    {
        if (!isReady)
        {
            return;
        }

        vertices[0] = Vector3.zero;
        for (int i = 0; i <= rayCount; i++)
        {
            float amount = i / (float)rayCount;
            float angle = Mathf.Lerp(-viewAngle * 0.5f, viewAngle * 0.5f, amount);
            Vector2 direction = Quaternion.Euler(0f, 0f, -angle) * transform.up;

            RaycastHit2D wallHit = Physics2D.Raycast(
                transform.position, direction, viewDistance, obstacleMask);
            float visibleDistance = wallHit.collider == null ? viewDistance : wallHit.distance;
            Vector3 point = transform.position + (Vector3)(direction * visibleDistance);
            vertices[i + 1] = transform.InverseTransformPoint(point);
        }

        visionMesh.vertices = vertices;
    }

    public void Setup(float distance, float angle, LayerMask obstacles, Color areaColor,
        int segmentCount)
    {
        if (meshRenderer == null || meshRenderer.sharedMaterial == null)
        {
            return;
        }

        viewDistance = distance;
        viewAngle = angle;
        obstacleMask = obstacles;
        viewColor = areaColor;

        rayCount = Mathf.Max(4, segmentCount);
        vertices = new Vector3[rayCount + 2];
        Color[] vertexColors = new Color[vertices.Length];
        for (int i = 0; i < vertexColors.Length; i++)
        {
            vertexColors[i] = Color.white;
        }

        int[] triangles = new int[rayCount * 3];
        for (int i = 0; i < rayCount; i++)
        {
            int triangleStart = i * 3;
            triangles[triangleStart] = 0;
            triangles[triangleStart + 1] = i + 2;
            triangles[triangleStart + 2] = i + 1;
        }

        visionMesh.vertices = vertices;
        visionMesh.colors = vertexColors;
        visionMesh.triangles = triangles;
        visionMesh.bounds = new Bounds(Vector3.zero,
            new Vector3(distance * 2f, distance * 2f, 0.1f));
        meshRenderer.sharedMaterial.color = viewColor;
        isReady = true;
    }

    public void SetViewDistance(float distance)
    {
        viewDistance = distance;
    }

    private void OnDestroy()
    {
        if (visionMesh != null)
        {
            Destroy(visionMesh);
        }

        if (meshRenderer != null && meshRenderer.sharedMaterial != null)
        {
            Destroy(meshRenderer.sharedMaterial);
        }
    }
}
