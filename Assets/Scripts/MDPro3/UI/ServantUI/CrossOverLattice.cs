using UnityEngine;
using UnityEngine.UI;

namespace MDPro3.UI.ServantUI
{
    public sealed class CrossOverLattice : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r=rectTransform.rect;
            float dx=Mathf.Max(1,r.width/14),dy=Mathf.Max(1,r.height/8);
            for(int row=0;row<8;row++) for(int col=0;col<14;col++)
            {
                var origin=new Vector2(r.xMin+col*dx,r.yMin+row*dy);
                Line(mesh,origin,origin+new Vector2(dx,0));
                Line(mesh,origin,origin+new Vector2(dx,dy));
                Line(mesh,origin+new Vector2(dx,0),origin+new Vector2(0,dy));
            }
        }
        private void Line(VertexHelper mesh,Vector2 from,Vector2 to)
        {
            int index=mesh.currentVertCount;
            var side=Vector2.Perpendicular((to-from).normalized)*.55f;
            mesh.AddVert(from-side,color,Vector2.zero); mesh.AddVert(from+side,color,Vector2.zero);
            mesh.AddVert(to+side,color,Vector2.zero); mesh.AddVert(to-side,color,Vector2.zero);
            mesh.AddTriangle(index,index+1,index+2); mesh.AddTriangle(index,index+2,index+3);
        }
    }
}
