using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class SlimeMetaball : MonoBehaviour
{
    [Header("粒の設定")]
    public int particleCount = 14;
    public float particleRadius = 0.32f;

    [Header("表面の設定")]
    public float surfaceThreshold = 1.0f;
    public float gridSize = 0.14f;
    public float boundsExtent = 2.2f;

    [Header("潰れる設定")]
    public float splatSpread = 2.3f;
    public float centerMoundHeight = 0.04f;
    public float splatLerpSpeed = 12f;

    [Header("接地補正")]
    public bool snapToGroundOnSplat = true;
    public float groundOffset = -0.02f;
    public float groundSnapSpeed = 18f;

    private float groundY = 0f;
    private bool hasGroundY = false;
    private Rigidbody rb;

    private struct BlobParticle
    {
        public Vector3 baseOffset;
        public float radiusScale;
        public float phase;
        public bool isCenter;
    }

    private readonly List<BlobParticle> particles = new List<BlobParticle>();
    private readonly List<Vector3> vertices = new List<Vector3>();
    private readonly List<int> triangles = new List<int>();

    private Mesh mesh;

    private readonly Vector3[] positions = new Vector3[8];
    private readonly float[] values = new float[8];
    private readonly Vector3[] tetraPositions = new Vector3[4];
    private readonly float[] tetraValues = new float[4];

    private readonly int[] inside = new int[4];
    private readonly int[] outside = new int[4];

    private float elapsedTime = 0f;
    private float squashAmount = 0f;
    private float targetSquash = 0f;
    private bool hasSplatted = false;
    private float splatYaw = 0f;

    private static readonly Vector3[] cornerOffsets =
    {
        new Vector3(0, 0, 0), new Vector3(1, 0, 0),
        new Vector3(1, 1, 0), new Vector3(0, 1, 0),
        new Vector3(0, 0, 1), new Vector3(1, 0, 1),
        new Vector3(1, 1, 1), new Vector3(0, 1, 1)
    };

    private static readonly int[,] tetrahedra =
    {
        { 0, 5, 1, 6 }, { 0, 1, 2, 6 }, { 0, 2, 3, 6 },
        { 0, 3, 7, 6 }, { 0, 7, 4, 6 }, { 0, 4, 5, 6 }
    };


    void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    void Start()
    {
        mesh = new Mesh { name = "Metaball Mesh" };

        // 頂点数が多くても扱えるようにする
        mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        GetComponent<MeshFilter>().mesh = mesh;

        RebuildSplatLayout(seed: Random.Range(0, 100000));
        GenerateMesh();
    }

    void Update()
    {
        elapsedTime += Time.deltaTime;
        squashAmount = Mathf.Lerp(squashAmount, targetSquash, Time.deltaTime * splatLerpSpeed);

        GenerateMesh();
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.contactCount > 0)
        {
            groundY = collision.GetContact(0).point.y;
            hasGroundY = true;
        }

        float impact = Mathf.Clamp(collision.relativeVelocity.magnitude / 6f, 0.6f, 1.4f);
        targetSquash = impact;

        if (!hasSplatted)
        {
            hasSplatted = true;
            splatYaw = Random.Range(0f, 360f);
            RebuildSplatLayout(Random.Range(0, 100000));
        }
    }

    void RebuildSplatLayout(int seed)
    {
        Random.State oldState = Random.state;
        Random.InitState(seed);

        particles.Clear();

        // 1. 中央の盛り上がり用（濃い核）
        int centerCount = Mathf.Max(2, particleCount / 4);
        for (int i = 0; i < centerCount; i++)
        {
            particles.Add(new BlobParticle
            {
                baseOffset = new Vector3(
                    Random.Range(-0.14f, 0.14f),
                    Random.Range(0.02f, 0.12f),
                    Random.Range(-0.14f, 0.14f)
                ),
                radiusScale = Random.Range(0.95f, 1.25f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                isCenter = true
            });
        }

        // 2. 偏った腕＋飛び散り粒（サテライト）
        int outerCount = Mathf.Max(4, particleCount - centerCount);
        for (int i = 0; i < outerCount; i++)
        {
            // 特定の角度に集まりやすい偏りを作る
            float baseAngle = (i / (float)outerCount) * Mathf.PI * 2f;
            float bias = Mathf.Sin(baseAngle * 2f + Random.Range(-0.6f, 0.6f)) * 0.45f;
            float angle = baseAngle + bias + Random.Range(-0.25f, 0.25f);

            bool isDroplet = (i % 3 == 0); // 飛び散り粒を混ぜる
            float dist = isDroplet
                ? Random.Range(0.65f, 1.15f)
                : Random.Range(0.25f, 0.72f);

            Vector3 dir = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            particles.Add(new BlobParticle
            {
                baseOffset = dir * dist,
                radiusScale = isDroplet ? Random.Range(0.45f, 0.72f) : Random.Range(0.75f, 1.15f),
                phase = Random.Range(0f, Mathf.PI * 2f),
                isCenter = false
            });
        }

        Random.state = oldState;
    }

    Vector3 GetParticlePosition(in BlobParticle p)
    {
        float wobble = 0.03f * Mathf.Sin(elapsedTime * 2.2f + p.phase);

        if (!hasSplatted)
        {
            // 落下中は少し縦長・丸みのある塊に寄せる
            Vector3 airPos = p.baseOffset * 0.35f;
            airPos.y = (p.isCenter ? 0.12f : -0.05f) + wobble;
            return airPos;
        }

        // 着地後は回転＋非対称に広げる
        Quaternion yawRot = Quaternion.Euler(0f, splatYaw, 0f);
        Vector3 rotated = yawRot * p.baseOffset;

        float spread = p.isCenter ? 0.35f : splatSpread * squashAmount;
        float x = rotated.x * spread;
        float z = rotated.z * spread;

        // 中央は盛り上がり、外周ほど薄くする
        float radial = new Vector2(x, z).magnitude;
        float heightFalloff = Mathf.Clamp01(1f - radial / (splatSpread * 1.25f));
        float y = p.isCenter
            ? centerMoundHeight * squashAmount + wobble * 0.4f
            : (-0.08f + centerMoundHeight * 0.45f * heightFalloff) + wobble * 0.25f;

        return new Vector3(x, y, z);
    }

    float CalculateField(Vector3 position)
    {
        float field = 0f;
        float yCompress = Mathf.Lerp(1f, 0.30f, squashAmount);

        for (int i = 0; i < particles.Count; i++)
        {
            BlobParticle p = particles[i];
            Vector3 pPos = GetParticlePosition(in p);

            Vector3 delta = position - pPos;
            delta.y /= yCompress;

            float r = particleRadius * p.radiusScale;
            if (hasSplatted && !p.isCenter)
            {
                // フチを薄くして「ベちゃっ」とした輪郭にする
                r *= Mathf.Lerp(1f, 0.72f, squashAmount);
            }

            float distSq = delta.sqrMagnitude;
            field += (r * r) / (distSq + 0.0001f);
        }

        return field;
    }

    void GenerateMesh()
    {
        vertices.Clear();
        triangles.Clear();

        Vector3 min = new Vector3(-boundsExtent, -0.8f, -boundsExtent);
        Vector3 max = new Vector3(boundsExtent, 1.2f, boundsExtent);

        int countX = Mathf.CeilToInt((max.x - min.x) / gridSize);
        int countY = Mathf.CeilToInt((max.y - min.y) / gridSize);
        int countZ = Mathf.CeilToInt((max.z - min.z) / gridSize);

        for (int x = 0; x < countX; x++)
        {
            for (int y = 0; y < countY; y++)
            {
                for (int z = 0; z < countZ; z++)
                {
                    Vector3 basePosition = min + new Vector3(x, y, z) * gridSize;

                    for (int i = 0; i < 8; i++)
                    {
                        positions[i] = basePosition + cornerOffsets[i] * gridSize;
                        values[i] = CalculateField(positions[i]);
                    }

                    for (int t = 0; t < 6; t++)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            int index = tetrahedra[t, i];
                            tetraPositions[i] = positions[index];
                            tetraValues[i] = values[index];
                        }

                        PolygoniseTetra(tetraPositions, tetraValues);
                    }
                }
            }
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        // 元の mesh.Clear() 〜 ApplyGroundSnap() の部分をこれに差し替え
        BuildSmoothMesh();
        ApplyGroundSnap();
    }

    private void BuildSmoothMesh()
    {
        // 1. 近い座標の頂点を同一キーにまとめて頂点インデックスを共有（段差・ハードエッジ軽減）
        Dictionary<Vector3Int, int> weldMap = new Dictionary<Vector3Int, int>(vertices.Count);
        List<Vector3> weldedVerts = new List<Vector3>(vertices.Count);
        List<int> weldedTris = new List<int>(triangles.Count);

        for (int i = 0; i < triangles.Count; i++)
        {
            Vector3 v = vertices[triangles[i]];
            Vector3Int key = new Vector3Int(
                Mathf.RoundToInt(v.x * 1000f),
                Mathf.RoundToInt(v.y * 1000f),
                Mathf.RoundToInt(v.z * 1000f)
            );

            if (!weldMap.TryGetValue(key, out int newIndex))
            {
                newIndex = weldedVerts.Count;
                weldMap[key] = newIndex;
                weldedVerts.Add(v);
            }
            weldedTris.Add(newIndex);
        }

        mesh.Clear();
        mesh.SetVertices(weldedVerts);
        mesh.SetTriangles(weldedTris, 0);

        // 2. 共有頂点で法線を計算し、さらにスカラー場の勾配を混ぜてヌルっとさせる
        mesh.RecalculateNormals();
        Vector3[] normals = mesh.normals;
        for (int i = 0; i < weldedVerts.Count; i++)
        {
            Vector3 gradNormal = ComputeGradientNormal(weldedVerts[i]);
            if (gradNormal.sqrMagnitude > 0.0001f)
            {
                normals[i] = Vector3.Slerp(normals[i], gradNormal, 0.55f).normalized;
            }
        }
        mesh.normals = normals;
        mesh.RecalculateBounds();
    }

    private Vector3 ComputeGradientNormal(Vector3 p)
    {
        float eps = gridSize * 0.25f;
        float dx = CalculateField(p + new Vector3(eps, 0f, 0f)) - CalculateField(p - new Vector3(eps, 0f, 0f));
        float dy = CalculateField(p + new Vector3(0f, eps, 0f)) - CalculateField(p - new Vector3(0f, eps, 0f));
        float dz = CalculateField(p + new Vector3(0f, 0f, eps)) - CalculateField(p - new Vector3(0f, 0f, eps));

        // スカラー場は外側へ向かうほど値が下がるので、符号を反転して外向き法線にする
        return new Vector3(-dx, -dy, -dz).normalized;
    }

    private void ApplyGroundSnap()
    {
        if (!snapToGroundOnSplat || !hasSplatted || !hasGroundY) return;

        float currentBottomWorldY = transform.TransformPoint(mesh.bounds.min).y;
        float targetBottomWorldY = groundY + groundOffset;
        float deltaY = Mathf.Clamp(targetBottomWorldY - currentBottomWorldY, -0.35f, 0.35f);

        float nextY = transform.position.y + deltaY * Mathf.Clamp01(Time.deltaTime * groundSnapSpeed);

        if (rb != null && !rb.isKinematic)
        {
            rb.linearVelocity = new Vector3(rb.linearVelocity.x * 0.2f, 0f, rb.linearVelocity.z * 0.2f);
            rb.position = new Vector3(rb.position.x, nextY, rb.position.z);
        }
        else
        {
            transform.position = new Vector3(transform.position.x, nextY, transform.position.z);
        }
    }

    void PolygoniseTetra(Vector3[] pos, float[] val)
    {
        int insideCount = 0;
        int outsideCount = 0;

        for (int i = 0; i < 4; i++)
        {
            if (val[i] >= surfaceThreshold) inside[insideCount++] = i;
            else outside[outsideCount++] = i;
        }

        if (insideCount == 0 || insideCount == 4) return;

        if (insideCount == 1)
        {
            Vector3 a = Interpolate(pos[inside[0]], pos[outside[0]], val[inside[0]], val[outside[0]]);
            Vector3 b = Interpolate(pos[inside[0]], pos[outside[1]], val[inside[0]], val[outside[1]]);
            Vector3 c = Interpolate(pos[inside[0]], pos[outside[2]], val[inside[0]], val[outside[2]]);
            AddTriangle(a, b, c);
        }
        else if (insideCount == 3)
        {
            Vector3 a = Interpolate(pos[outside[0]], pos[inside[0]], val[outside[0]], val[inside[0]]);
            Vector3 b = Interpolate(pos[outside[0]], pos[inside[1]], val[outside[0]], val[inside[1]]);
            Vector3 c = Interpolate(pos[outside[0]], pos[inside[2]], val[outside[0]], val[inside[2]]);
            AddTriangle(a, b, c);
        }
        else if (insideCount == 2)
        {
            Vector3 a = Interpolate(pos[inside[0]], pos[outside[0]], val[inside[0]], val[outside[0]]);
            Vector3 b = Interpolate(pos[inside[0]], pos[outside[1]], val[inside[0]], val[outside[1]]);
            Vector3 c = Interpolate(pos[inside[1]], pos[outside[0]], val[inside[1]], val[outside[0]]);
            Vector3 d = Interpolate(pos[inside[1]], pos[outside[1]], val[inside[1]], val[outside[1]]);
            AddTriangle(a, b, c);
            AddTriangle(b, d, c);
        }
    }

    Vector3 Interpolate(Vector3 a, Vector3 b, float valueA, float valueB)
    {
        float denom = valueB - valueA;
        if (Mathf.Abs(denom) < 1e-5f) return a;
        float t = Mathf.Clamp01((surfaceThreshold - valueA) / denom);
        return Vector3.Lerp(a, b, t);
    }

    void AddTriangle(Vector3 a, Vector3 b, Vector3 c)
    {
        Vector3 center = (a + b + c) / 3f;
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
        float checkDistance = gridSize * 0.1f;

        if (CalculateField(center + normal * checkDistance) > CalculateField(center - normal * checkDistance))
        {
            (b, c) = (c, b);
        }

        int index = vertices.Count;
        vertices.Add(a);
        vertices.Add(b);
        vertices.Add(c);
        triangles.Add(index);
        triangles.Add(index + 1);
        triangles.Add(index + 2);
    }
}