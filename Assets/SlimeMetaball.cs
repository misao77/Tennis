
using UnityEngine;
using System.Collections.Generic;

[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class SlimeMetaball : MonoBehaviour
{
    [Header("粒の設定")]
    public int particleCount = 8;
    public float particleRadius = 0.35f;

    [Header("表面の設定")]
    public float surfaceThreshold = 1.0f;
    public float gridSize = 0.15f;

    private List<Vector3> particles = new List<Vector3>();
    private Mesh mesh;
    private float elapsedTime = 0f;

    // 衝突による変形
    private float squashAmount = 0f;
    private float squashTimer = 0f;

    public float squashDuration = 1.0f;

    // 立方体の8頂点
    private readonly Vector3[] cornerOffsets =
    {
        new Vector3(0, 0, 0),
        new Vector3(1, 0, 0),
        new Vector3(1, 1, 0),
        new Vector3(0, 1, 0),
        new Vector3(0, 0, 1),
        new Vector3(1, 0, 1),
        new Vector3(1, 1, 1),
        new Vector3(0, 1, 1)
    };

    // 立方体を6個の四面体に分割
    private readonly int[,] tetrahedra =
    {
        { 0, 5, 1, 6 },
        { 0, 1, 2, 6 },
        { 0, 2, 3, 6 },
        { 0, 3, 7, 6 },
        { 0, 7, 4, 6 },
        { 0, 4, 5, 6 }
    };

    void Start()
    {
        mesh = new Mesh();
        mesh.name = "Metaball Mesh";

        GetComponent<MeshFilter>().mesh = mesh;

        CreateParticles();
        GenerateMesh();
    }

    void Update()
    {
        //Debug.Log("スライム動作中");
        elapsedTime += Time.deltaTime;

        // 衝突後の変形量を計算
        if (squashTimer > 0f)
        {
            squashTimer -= Time.deltaTime;

            float t = 1f - squashTimer / squashDuration;
            squashAmount = Mathf.Sin(t * Mathf.PI);
        }
        else
        {
            squashAmount = 0f;
        }

        // 粒を動かす
        for (int i = 0; i < particles.Count; i++)
        {
            float angle = i * Mathf.PI * 2f / particleCount;

            // 方向ごとに異なる広がり方
            float irregularity =
                1.0f
                + 0.35f * Mathf.Sin(angle * 3f + 0.4f)
                + 0.25f * Mathf.Sin(angle * 5f + 1.2f)
                + 0.15f * Mathf.Sin(angle * 7f + 0.7f);

            // 通常時の半径
            float radius = 0.25f +
                0.07f * Mathf.Sin(elapsedTime * 1.5f + i * 0.8f);

            // 衝突時に不規則に広げる
            radius *= 1f + squashAmount * 1.8f * irregularity;

            // 上下の動き
            float y = 0.08f *
                Mathf.Sin(elapsedTime * 2f + i * 1.3f);

            // 衝突時に縦方向を縮める
            y *= 1f - squashAmount * 0.7f;

            particles[i] = new Vector3(
                Mathf.Cos(angle) * radius,
                y,
                Mathf.Sin(angle) * radius
            );
        }

        GenerateMesh();
    }

    void OnCollisionEnter(Collision collision)
    {
        squashTimer = squashDuration;

        Debug.Log("地面に衝突！スライムが変形します！");
    }

    void CreateParticles()
    {
        particles.Clear();

        for (int i = 0; i < particleCount; i++)
        {
            float angle = i * Mathf.PI * 2f / particleCount;

            Vector3 position = new Vector3(
                Mathf.Cos(angle) * 0.25f,
                0f,
                Mathf.Sin(angle) * 0.25f
            );

            particles.Add(position);
        }

        Debug.Log("粒の数：" + particles.Count);
    }

    // 粒から受ける影響力を計算
    float CalculateField(Vector3 position)
    {
        float field = 0f;

        foreach (Vector3 particle in particles)
        {
            Vector3 delta = position - particle;

            // 衝突時は縦方向を圧縮
            delta.y /= Mathf.Lerp(1f, 0.55f, squashAmount);

            float distanceSquared = delta.sqrMagnitude;

            field += (particleRadius * particleRadius) /
                     (distanceSquared + 0.0001f);
        }

        return field;
    }

    void GenerateMesh()
    {
        List<Vector3> vertices = new List<Vector3>();
        List<int> triangles = new List<int>();

        Vector3 min = new Vector3(-1.3f, -1.3f, -1.3f);
        Vector3 max = new Vector3(1.3f, 1.3f, 1.3f);

        int countX = Mathf.CeilToInt((max.x - min.x) / gridSize);
        int countY = Mathf.CeilToInt((max.y - min.y) / gridSize);
        int countZ = Mathf.CeilToInt((max.z - min.z) / gridSize);

        for (int x = 0; x < countX; x++)
        {
            for (int y = 0; y < countY; y++)
            {
                for (int z = 0; z < countZ; z++)
                {
                    Vector3[] positions = new Vector3[8];
                    float[] values = new float[8];

                    Vector3 basePosition = min +
                        new Vector3(x, y, z) * gridSize;

                    for (int i = 0; i < 8; i++)
                    {
                        positions[i] =
                            basePosition + cornerOffsets[i] * gridSize;

                        values[i] = CalculateField(positions[i]);
                    }

                    for (int t = 0; t < 6; t++)
                    {
                        Vector3[] tetraPositions = new Vector3[4];
                        float[] tetraValues = new float[4];

                        for (int i = 0; i < 4; i++)
                        {
                            int index = tetrahedra[t, i];

                            tetraPositions[i] = positions[index];
                            tetraValues[i] = values[index];
                        }

                        PolygoniseTetra(
                            tetraPositions,
                            tetraValues,
                            vertices,
                            triangles
                        );
                    }
                }
            }
        }

        mesh.Clear();
        mesh.SetVertices(vertices);
        mesh.SetTriangles(triangles, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        Debug.Log("メッシュ生成完了！");
    }

    // 四面体の表面を作る
    void PolygoniseTetra(
        Vector3[] positions,
        float[] values,
        List<Vector3> vertices,
        List<int> triangles)
    {
        List<int> inside = new List<int>();
        List<int> outside = new List<int>();

        for (int i = 0; i < 4; i++)
        {
            if (values[i] >= surfaceThreshold)
                inside.Add(i);
            else
                outside.Add(i);
        }

        if (inside.Count == 0 || inside.Count == 4)
            return;

        if (inside.Count == 1)
        {
            Vector3 a = Interpolate(
                positions[inside[0]], positions[outside[0]],
                values[inside[0]], values[outside[0]]);

            Vector3 b = Interpolate(
                positions[inside[0]], positions[outside[1]],
                values[inside[0]], values[outside[1]]);

            Vector3 c = Interpolate(
                positions[inside[0]], positions[outside[2]],
                values[inside[0]], values[outside[2]]);

            AddTriangle(a, b, c, vertices, triangles);
        }
        else if (inside.Count == 3)
        {
            Vector3 a = Interpolate(
                positions[outside[0]], positions[inside[0]],
                values[outside[0]], values[inside[0]]);

            Vector3 b = Interpolate(
                positions[outside[0]], positions[inside[1]],
                values[outside[0]], values[inside[1]]);

            Vector3 c = Interpolate(
                positions[outside[0]], positions[inside[2]],
                values[outside[0]], values[inside[2]]);

            AddTriangle(a, b, c, vertices, triangles);
        }
        else if (inside.Count == 2)
        {
            Vector3 a = Interpolate(
                positions[inside[0]], positions[outside[0]],
                values[inside[0]], values[outside[0]]);

            Vector3 b = Interpolate(
                positions[inside[0]], positions[outside[1]],
                values[inside[0]], values[outside[1]]);

            Vector3 c = Interpolate(
                positions[inside[1]], positions[outside[0]],
                values[inside[1]], values[outside[0]]);

            Vector3 d = Interpolate(
                positions[inside[1]], positions[outside[1]],
                values[inside[1]], values[outside[1]]);

            AddTriangle(a, b, c, vertices, triangles);
            AddTriangle(b, d, c, vertices, triangles);
        }
    }

    // 表面と交差する位置を求める
    Vector3 Interpolate(
        Vector3 a, Vector3 b,
        float valueA, float valueB)
    {
        float t = (surfaceThreshold - valueA) /
                  (valueB - valueA);

        t = Mathf.Clamp01(t);

        return Vector3.Lerp(a, b, t);
    }

    // 三角形を追加

    void AddTriangle(
        Vector3 a, Vector3 b, Vector3 c,
        List<Vector3> vertices,
        List<int> triangles)
    {
        // 三角形の中心
        Vector3 center = (a + b + c) / 3f;

        // 三角形の法線
        Vector3 normal = Vector3.Cross(b - a, c - a).normalized;

        // 法線の向きが内側か外側かを調べる
        float checkDistance = gridSize * 0.1f;

        float front = CalculateField(center + normal * checkDistance);
        float back = CalculateField(center - normal * checkDistance);

        // 内側を向いていたら頂点の順番を反転
        if (front > back)
        {
            Vector3 temp = b;
            b = c;
            c = temp;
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
