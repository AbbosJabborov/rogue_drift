using UnityEngine;
using UnityEngine.UI;

namespace SmashyDawn
{
    // Leans a UI graphic to the right, for the slanted racing-plate look.
    public class UiSkew : BaseMeshEffect
    {
        public float slant = 0.2f;   // sideways shift per unit of height

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive()) return;
            float mid = graphic.rectTransform.rect.center.y;
            var v = new UIVertex();
            for (int i = 0; i < vh.currentVertCount; i++)
            {
                vh.PopulateUIVertex(ref v, i);
                v.position.x += (v.position.y - mid) * slant;
                vh.SetUIVertex(v, i);
            }
        }
    }
}
