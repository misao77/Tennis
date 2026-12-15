
using UnityEngine;

public class SlimeDeformation : MonoBehaviour
{
    private Mesh mesh;
    private Vector3[] originalVertices;
    private Vector3[] modifiedVertices;

    private Rigidbody rb;

    private bool isSquashing = false;
    private float squashTimer = 0f;

    // 変形にかかる時間
    private float squashDuration = 0.3f;

    // 変形の強さ
    private float squashAmount = 0f;

    private float minY;
    private float maxY;

    void Start()
    {
        // メッシュを取得
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        mesh = meshFilter.mesh;

        // Rigidbodyを取得
        rb = GetComponent<Rigidbody>();

        // 元の頂点を保存
        originalVertices = mesh.vertices;
        modifiedVertices = new Vector3[originalVertices.Length];

        // 頂点の高さの最大値と最小値
        minY = float.MaxValue;
        maxY = float.MinValue;

        foreach (Vector3 vertex in originalVertices)
        {
            minY = Mathf.Min(minY, vertex.y);
            maxY = Mathf.Max(maxY, vertex.y);
        }

        Debug.Log("頂点数：" + originalVertices.Length);
    }

    void Update()
    {
        if (!isSquashing)
        {
            return;
        }

        // 変形時間を進める
        squashTimer += Time.deltaTime;

        // 0から1まで変化させる
        float t = Mathf.Clamp01(squashTimer / squashDuration);

        squashAmount = Mathf.SmoothStep(0f, 1f, t);

        // 頂点を変形
        DeformMesh();

        // 変形終了
        if (t >= 1f)
        {
            isSquashing = false;
        }
    }

    void OnCollisionEnter(Collision collision)
    {
        // 床に衝突したか確認
        if (collision.gameObject.CompareTag("Floor"))
        {
            if (isSquashing)
            {
                return;
            }

            // 物理演算を停止
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;

            // 変形開始
            isSquashing = true;
            squashTimer = 0f;

            Debug.Log("スライムが着地しました！");
        }
    }



    void DeformMesh()
    {
        for (int i = 0; i < originalVertices.Length; i++)
        {
            Vector3 vertex = originalVertices[i];

            // 頂点の高さ（0～1）
            float height = Mathf.InverseLerp(
                minY,
                maxY,
                vertex.y
            );

            // 下側ほど影響を強くする
            float lowerInfluence =
                1f - Mathf.SmoothStep(0.1f, 0.85f, height);

            // 中心からの水平距離
            float distance = new Vector2(
                vertex.x,
                vertex.z
            ).magnitude;

            // 外側ほど影響を強くする
            float radialInfluence = Mathf.SmoothStep(
                0.05f,
                0.45f,
                distance
            );

            // 頂点が向いている方向
            float angle = Mathf.Atan2(vertex.z, vertex.x);

            // 方向によって広がり方を変える
            float irregularity =
                1.0f
                + 0.45f * Mathf.Sin(angle * 3.0f)
                + 0.25f * Mathf.Sin(angle * 5.0f + 1.2f);

            // 高さと距離を組み合わせた影響度
            float weight = lowerInfluence * radialInfluence;

            // 頂点の位置からノイズを取得
            float noise = Mathf.PerlinNoise(
                (vertex.x + 1f) * 4f,
                (vertex.z + 1f) * 4f
            );

            // ノイズを0.75～1.25の範囲に変換
            float noiseInfluence = Mathf.Lerp(
                0.75f,
                1.25f,
                noise
            );

            // 不規則な横方向への広がり
            float expand =
                1f + 5.0f * squashAmount
                * weight * irregularity * noiseInfluence;

            vertex.x = originalVertices[i].x * expand;
            vertex.z = originalVertices[i].z * expand;

            // 縦方向への圧縮
            float verticalScale = 1f - 0.35f * squashAmount;

            vertex.y = minY +
                (originalVertices[i].y - minY) * verticalScale;

            // ノイズによって頂点を外側・内側に動かす
            Vector3 normalDirection = originalVertices[i].normalized;

            float bump =
                (noise - 0.5f) * 0.5f * squashAmount * weight;

            vertex += normalDirection * bump;

            modifiedVertices[i] = vertex;

            // 少しだけ高さにも不規則さを加える
            vertex.y +=
                0.04f * squashAmount * weight
                * Mathf.Sin(angle * 4.0f);

            modifiedVertices[i] = vertex;
        }

        // メッシュを更新
        mesh.vertices = modifiedVertices;

        // 法線と境界を再計算
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();

        Debug.Log("メッシュ変形中");
    }

}
