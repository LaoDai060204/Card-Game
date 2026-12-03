using UnityEngine;
using UnityEngine.UI;

namespace MDPro3.UI.ServantUI
{
    public sealed class CrossOverPlate : Image
    {
        // Geometry and pointer hit area share the same angled ends.
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r=GetPixelAdjustedRect();
            float inset=Mathf.Min(r.height,r.width*.16f);
            mesh.AddVert(new Vector3(r.xMin,r.yMin),color,Vector2.zero);
            mesh.AddVert(new Vector3(r.xMin+inset,r.yMax),color,Vector2.up);
            mesh.AddVert(new Vector3(r.xMax,r.yMax),color,Vector2.one);
            mesh.AddVert(new Vector3(r.xMax-inset,r.yMin),color,Vector2.right);
            mesh.AddTriangle(0,1,2); mesh.AddTriangle(0,2,3);
        }
        public override bool Raycast(Vector2 screenPoint,Camera eventCamera)
        {
            if(!base.Raycast(screenPoint,eventCamera) || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform,screenPoint,eventCamera,out var p))return false;
            Rect r=rectTransform.rect;
            float inset=Mathf.Min(r.height,r.width*.16f);
            float offset=Mathf.InverseLerp(r.yMin,r.yMax,p.y)*inset;
            return r.Contains(p) && p.x>=r.xMin+offset && p.x<=r.xMax-inset+offset;
        }
    }
}
