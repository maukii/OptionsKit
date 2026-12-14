using UnityEngine;
using UnityEngine.UI;

// Shades a UI graphic from one colour at the top to another at the bottom
[AddComponentMenu("")]
public class OptionsKitGradient : BaseMeshEffect
{
    public Color top = Color.white;
    public Color bottom = Color.white;

    public override void ModifyMesh(VertexHelper vertices)
    {
        if (!IsActive() || vertices.currentVertCount == 0) return;
        var rect = ((RectTransform)transform).rect;
        var vertex = new UIVertex();
        for (int i = 0; i < vertices.currentVertCount; i++)
        {
            vertices.PopulateUIVertex(ref vertex, i);
            float t = Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y);
            vertex.color = (Color)vertex.color * Color.Lerp(bottom, top, t);
            vertices.SetUIVertex(vertex, i);
        }
    }
}
