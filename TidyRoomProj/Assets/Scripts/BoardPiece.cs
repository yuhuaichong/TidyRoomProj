using System.Collections.Generic;
using UnityEngine;

namespace TidyRoom
{
    public sealed class BoardPiece
    {
        public readonly int Index, Type;
        public readonly SpriteRenderer View;
        public readonly Vector2[] Image, Touch;
        public readonly Rect Bounds;
        public bool Removed;
        sealed class Overlap
        {
            public BoardPiece top;
            public int[] cells;
            public bool restsOnThisPiece;
        }
        const int Grid=40;
        readonly List<Overlap> covers=new List<Overlap>();
        List<Vector2> samples;
        List<Vector2> Samples()
        {
            if(samples!=null)return samples;
            samples=new List<Vector2>(Grid*Grid);
            for(int y=0;y<Grid;y++)
                for(int x=0;x<Grid;x++)
                {
                    var point=new Vector2(Bounds.xMin+(x+.5f)*Bounds.width/Grid,Bounds.yMin+(y+.5f)*Bounds.height/Grid);
                    if(Inside(point,Image))samples.Add(point);
                }
            return samples;
        }

        public BoardPiece(RoomItem data, int index, Transform parent)
        {
            Index = index;
            Type = int.Parse(data.Id.Split('-')[0]);
            var obj = new GameObject(data.Id);
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition = new Vector3(data.X, data.Y) / RoomCatalog.PixelsPerUnit;
            obj.transform.localRotation = Quaternion.Euler(0,0,data.Angle);
            obj.transform.localScale = new Vector3(data.ScaleX, data.ScaleY, 1);
            View = obj.AddComponent<SpriteRenderer>();
            View.sprite = Resources.Load<Sprite>("RoomItems/"+data.Id);
            if (!View.sprite) throw new System.InvalidOperationException("Missing room sprite "+data.Id);
            View.sortingLayerName = "Background";
            View.sortingOrder = 2+index*2;
            var shape = RoomCatalog.Shape(data.Id);
            var half = View.sprite.bounds.extents * RoomCatalog.PixelsPerUnit;
            var rectangle = new[]{new Vector2(-half.x,-half.y),new Vector2(-half.x,half.y),new Vector2(half.x,half.y),new Vector2(half.x,-half.y)};
            Image = TransformShape(data,shape != null && shape.image.Length>2 ? shape.image : rectangle);
            Touch = shape != null && shape.touch.Length>2 ? TransformShape(data,shape.touch) : Image;
            var min = Image[0]; var max = min;
            foreach (var point in Image) { min = Vector2.Min(min,point); max = Vector2.Max(max,point); }
            Bounds = Rect.MinMaxRect(min.x,min.y,max.x,max.y);
        }
        static Vector2[] TransformShape(RoomItem item, Vector2[] vertices)
        {
            var result = new Vector2[vertices.Length];
            var rotation = Quaternion.Euler(0,0,item.Angle);
            for(int i=0;i<vertices.Length;i++)
                result[i] = (Vector2)(rotation * Vector2.Scale(vertices[i], new Vector2(item.ScaleX,item.ScaleY)))+new Vector2(item.X,item.Y);
            return result;
        }
        public static bool Inside(Vector2 point, Vector2[] poly)
        {
            bool inside=false;
            for(int i=0,j=poly.Length-1;i<poly.Length;j=i++)
            {
                Vector2 a=poly[i],b=poly[j];
                if ((a.y>point.y)!=(b.y>point.y) && point.x<(b.x-a.x)*(point.y-a.y)/(b.y-a.y)+a.x)
                    inside=!inside;
            }
            return inside;
        }
        public bool Contains(Vector2 point) => Inside(point,Touch) || Bounds.Contains(point)&&Inside(point,Image);
        public float DistanceSquared(Vector2 point)
        {
            if(Contains(point))return 0;
            float min=EdgeDistanceSquared(point,Image);
            return Image==Touch?min:Mathf.Min(min,EdgeDistanceSquared(point,Touch));
        }
        static float EdgeDistanceSquared(Vector2 point,Vector2[] polygon)
        {
            float best=float.PositiveInfinity;
            for(int i=0,j=polygon.Length-1;i<polygon.Length;j=i++)
            {
                var start=polygon[j];
                var edge=polygon[i]-start;
                float t=edge.sqrMagnitude>0?Mathf.Clamp01(Vector2.Dot(point-start,edge)/edge.sqrMagnitude):0;
                best=Mathf.Min(best,(point-(start+t*edge)).sqrMagnitude);
            }
            return best;
        }
        public void RegisterCover(BoardPiece top)
        {
            if (!Bounds.Overlaps(top.Bounds)) return;
            var own=Samples();
            var above=top.Samples();
            var cells=new List<int>();
            for(int i=0;i<own.Count;i++)
                if(top.Bounds.Contains(own[i]) && Inside(own[i],top.Image))cells.Add(i);
            int supported=0;
            foreach(var point in above)
                if(Bounds.Contains(point) && Inside(point,Image))supported++;
            bool rests=above.Count>0 && supported>=above.Count*.5f;
            if(rests||cells.Count>=own.Count*.01f)
                covers.Add(new Overlap{top=top,cells=cells.ToArray(),restsOnThisPiece=rests});
        }
        public bool Covered()
        {
            if(covers.Count==0)return false;
            var own=Samples();
            var union=new HashSet<int>();
            foreach(var link in covers)
            {
                if(link.top.Removed)continue;
                if(link.restsOnThisPiece)return true;
                union.UnionWith(link.cells);
                if(union.Count>=own.Count*.045f)return true;
            }
            return false;
        }
    }
}
