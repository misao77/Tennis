
using UnityEngine;
using UnityEngine.InputSystem;

public class SlimeDeformation : MonoBehaviour
{
    private Mesh mesh;
    private Vector3[] originalVertices;
    private Vector3[] modifiedVertices;

    void Start()
    {
        // MeshFilterからメッシュを取得
        MeshFilter meshFilter = GetComponent<MeshFilter>();
        mesh = meshFilter.mesh;

        // 元の頂点情報を保存
        originalVertices = mesh.vertices;
        modifiedVertices = new Vector3[originalVertices.Length];

        Debug.Log("頂点数：" + originalVertices.Length);
    }

    void Update()
    {
        // スペースキーを押している間、変形させる
        float squash = Keyboard.current != null &&
               Keyboard.current.spaceKey.isPressed ? 1.0f : 0.0f;

        for (int i = 0; i < originalVertices.Length; i++)
        {
            Vector3 vertex = originalVertices[i];

            // 頂点の中心からの距離
            float distance = vertex.magnitude;

            // 距離に応じた影響度
            float weight = Mathf.Clamp01(distance / 0.5f);

            // 横方向に広げる
            vertex.x *= 1.0f + 0.5f * squash * weight;
            vertex.z *= 1.0f + 0.5f * squash * weight;

            // 縦方向に縮める
            vertex.y *= 1.0f - 0.5f * squash * weight;

            modifiedVertices[i] = vertex;
        }

        // 頂点情報を更新
        mesh.vertices = modifiedVertices;

        // 法線と境界を再計算
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }
}
