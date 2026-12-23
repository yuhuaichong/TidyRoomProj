using System.Collections.Generic;
using UnityEngine;

namespace LxHdCode
{
    public sealed class PlayfieldTile
    {
        public readonly int OffsetEntry, KindEntry;
        public readonly SpriteRenderer PanelEntry;
        public readonly Vector2[] Picture, Contact;
        public readonly Rect Limits;
        public bool Removed;
        sealed class OverlapEntry
        {
            public PlayfieldTile top;
            public int[] cells;
            public bool restsOnThisPiece;
        }
        const int Matrix=40;
        readonly List<OverlapEntry> coversEntry=new List<OverlapEntry>();
        List<Vector2> samplesEntry;
        List<Vector2> SamplesEntry()
        {
            if(samplesEntry!=null)return samplesEntry;
            samplesEntry=new List<Vector2>(Matrix*Matrix);
            for(int yEntry=0;yEntry<Matrix;yEntry++)
                for(int xEntry=0;xEntry<Matrix;xEntry++)
                {
                    var spot=new Vector2(Limits.xMin+(xEntry+.5f)*Limits.width/Matrix,Limits.yMin+(yEntry+.5f)*Limits.height/Matrix);
                    if(InsideEntry(spot,Picture))samplesEntry.Add(spot);
                }
            return samplesEntry;
        }

        public PlayfieldTile(ChamberObject recordEntry, int offsetEntry, Transform ownerEntryEntry)
        {
            OffsetEntry = offsetEntry;
            KindEntry = int.Parse(recordEntry.Id.Split('-')[0]);
            var objEntry = new GameObject(recordEntry.Id);
            objEntry.transform.SetParent(ownerEntryEntry,false);
            objEntry.transform.localPosition = new Vector3(recordEntry.X, recordEntry.Y) / ChamberDirectory.PixelsPerUnitEntry;
            objEntry.transform.localRotation = Quaternion.Euler(0,0,recordEntry.Angle);
            objEntry.transform.localScale = new Vector3(recordEntry.ScaleX, recordEntry.ScaleY, 1);
            PanelEntry = objEntry.AddComponent<SpriteRenderer>();
            PanelEntry.sprite = Resources.Load<Sprite>("RoomItems/"+recordEntry.Id);
            if (!PanelEntry.sprite) throw new System.InvalidOperationException("Missing room sprite "+recordEntry.Id);
            PanelEntry.sortingLayerName = "Background";
            PanelEntry.sortingOrder = 2+offsetEntry*2;
            var shapeEntry = ChamberDirectory.ShapeEntry(recordEntry.Id);
            var halfEntry = PanelEntry.sprite.bounds.extents * ChamberDirectory.PixelsPerUnitEntry;
            var rectangleEntry = new[]{new Vector2(-halfEntry.x,-halfEntry.y),new Vector2(-halfEntry.x,halfEntry.y),new Vector2(halfEntry.x,halfEntry.y),new Vector2(halfEntry.x,-halfEntry.y)};
            Picture = PoseShape(recordEntry,shapeEntry != null && shapeEntry.image.Length>2 ? shapeEntry.image : rectangleEntry);
            Contact = shapeEntry != null && shapeEntry.touch.Length>2 ? PoseShape(recordEntry,shapeEntry.touch) : Picture;
            var minimumEntry = Picture[0]; var maximumEntry = minimumEntry;
            foreach (var spot in Picture) { minimumEntry = Vector2.Min(minimumEntry,spot); maximumEntry = Vector2.Max(maximumEntry,spot); }
            Limits = Rect.MinMaxRect(minimumEntry.x,minimumEntry.y,maximumEntry.x,maximumEntry.y);
        }
        static Vector2[] PoseShape(ChamberObject objectEntry, Vector2[] verticesEntry)
        {
            var outcomeEntry = new Vector2[verticesEntry.Length];
            var orientation = Quaternion.Euler(0,0,objectEntry.Angle);
            for(int iEntry=0;iEntry<verticesEntry.Length;iEntry++)
                outcomeEntry[iEntry] = (Vector2)(orientation * Vector2.Scale(verticesEntry[iEntry], new Vector2(objectEntry.ScaleX,objectEntry.ScaleY)))+new Vector2(objectEntry.X,objectEntry.Y);
            return outcomeEntry;
        }
        public static bool InsideEntry(Vector2 spot, Vector2[] polyEntry)
        {
            bool insideEntry=false;
            for(int iEntry=0,jEntry=polyEntry.Length-1;iEntry<polyEntry.Length;jEntry=iEntry++)
            {
                Vector2 aEntry=polyEntry[iEntry],bEntry=polyEntry[jEntry];
                if ((aEntry.y>spot.y)!=(bEntry.y>spot.y) && spot.x<(bEntry.x-aEntry.x)*(spot.y-aEntry.y)/(bEntry.y-aEntry.y)+aEntry.x)
                    insideEntry=!insideEntry;
            }
            return insideEntry;
        }
        public bool ContainsEntry(Vector2 spot) => InsideEntry(spot,Contact) || Limits.Contains(spot)&&InsideEntry(spot,Picture);
        public float SeparationSquared(Vector2 spot)
        {
            if(ContainsEntry(spot))return 0;
            float minimumEntry=EdgeSeparationSquared(spot,Picture);
            return Picture==Contact?minimumEntry:Mathf.Min(minimumEntry,EdgeSeparationSquared(spot,Contact));
        }
        static float EdgeSeparationSquared(Vector2 spot,Vector2[] polygonEntry)
        {
            float bestEntry=float.PositiveInfinity;
            for(int iEntry=0,jEntry=polygonEntry.Length-1;iEntry<polygonEntry.Length;jEntry=iEntry++)
            {
                var begin=polygonEntry[jEntry];
                var edgeEntry=polygonEntry[iEntry]-begin;
                float tEntry=edgeEntry.sqrMagnitude>0?Mathf.Clamp01(Vector2.Dot(spot-begin,edgeEntry)/edgeEntry.sqrMagnitude):0;
                bestEntry=Mathf.Min(bestEntry,(spot-(begin+tEntry*edgeEntry)).sqrMagnitude);
            }
            return bestEntry;
        }
        public void RegisterCoverEntry(PlayfieldTile upperEntry)
        {
            if (!Limits.Overlaps(upperEntry.Limits)) return;
            var ownEntry=SamplesEntry();
            var aboveEntry=upperEntry.SamplesEntry();
            var cellsEntry=new List<int>();
            for(int iEntry=0;iEntry<ownEntry.Count;iEntry++)
                if(upperEntry.Limits.Contains(ownEntry[iEntry]) && InsideEntry(ownEntry[iEntry],upperEntry.Picture))cellsEntry.Add(iEntry);
            int supportedEntry=0;
            foreach(var spot in aboveEntry)
                if(Limits.Contains(spot) && InsideEntry(spot,Picture))supportedEntry++;
            bool restsEntry=aboveEntry.Count>0 && supportedEntry>=aboveEntry.Count*.5f;
            if(restsEntry||cellsEntry.Count>=ownEntry.Count*.01f)
                coversEntry.Add(new OverlapEntry{top=upperEntry,cells=cellsEntry.ToArray(),restsOnThisPiece=restsEntry});
        }
        public bool CoveredEntry()
        {
            if(coversEntry.Count==0)return false;
            var ownEntry=SamplesEntry();
            var unionEntry=new HashSet<int>();
            foreach(var linkEntryEntry in coversEntry)
            {
                if(linkEntryEntry.top.Removed)continue;
                if(linkEntryEntry.restsOnThisPiece)return true;
                unionEntry.UnionWith(linkEntryEntry.cells);
                if(unionEntry.Count>=ownEntry.Count*.045f)return true;
            }
            return false;
        }
    }
}
