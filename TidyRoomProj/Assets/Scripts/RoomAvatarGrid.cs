using System;
using UnityEngine;

namespace TidyRoom
{
    public sealed class RoomAvatarGrid : MonoBehaviour
    {
        public Transform contents;
        public Transform area;
        static readonly Vector2 AreaCenter=new Vector2(.0035413504f,-1.3424413f),AreaSize=new Vector2(3.7553804f,2.8209891f);
        public Camera cameraView;
        public string[] keys;
        public Action<string> selected;
        public float MaximumOffset {get;private set;}
        public float Offset=>contents.localPosition.y-minimum;
        float minimum,velocity,lastY;
        bool dragging;
        public void Initialize(string[] avatars,Camera camera,Action<string> onSelected)
        {
            keys=avatars;cameraView=camera;selected=onSelected;
            var root=transform.Find("Root/GridArea/AvatarGridContainer");
            area=root;contents=root.Find("Contents");
            minimum=contents.localPosition.y/contents.localScale.y;
            MaximumOffset=Mathf.Max(0,Mathf.CeilToInt(keys.Length/3f)*1.2f*contents.localScale.y-2.35f);
            for(int i=0;i<keys.Length;i++)
            {
                var item=Instantiate(Resources.Load<GameObject>("Views/EditProfileAvatarItem"),contents,false).transform;
                item.name="Avatar"+keys[i];item.localPosition=new Vector3((i%3-1)*1.2f,-(i/3)*1.2f,0);
                item.Find("Root/Avatar").GetComponent<SpriteRenderer>().sprite=Resources.Load<Sprite>("Interface/AvatarIcon"+keys[i]);
            }
        }
        public void Select(string key)
        {
            for(int i=0;i<keys.Length;i++)
            {
                var root=contents.GetChild(i).Find("Root");bool active=keys[i]==key;
                root.Find("Frame").gameObject.SetActive(!active);root.Find("SelectedFrame").gameObject.SetActive(active);
            }
        }
        public bool Contains(Vector2 world)
        {
            var point=area.InverseTransformPoint(world);
            return Mathf.Abs(point.x-AreaCenter.x)<=AreaSize.x*.5f && Mathf.Abs(point.y-AreaCenter.y)<=AreaSize.y*.5f;
        }
        public void Tap(Vector2 world)
        {
            if(!Contains(world))return;
            foreach(Transform item in contents)
            {
                var local=item.InverseTransformPoint(world);
                if(Mathf.Abs(local.x)>.55f || Mathf.Abs(local.y)>.55f)continue;
                selected(item.name.Substring("Avatar".Length));return;
            }
        }
        public void ScrollBy(float delta)
        {
            velocity=0;var position=contents.localPosition;
            position.y=Mathf.Clamp(position.y+delta,minimum,minimum+MaximumOffset);contents.localPosition=position;
        }
        void Update()
        {
            if(!contents || !cameraView)return;
            var world=cameraView.ScreenToWorldPoint(Input.mousePosition);
            float current=contents.parent.InverseTransformPoint(world).y;
            if(Input.GetMouseButtonDown(0)){dragging=Contains(world);lastY=current;velocity=0;}
            if(Input.GetMouseButtonUp(0))dragging=false;
            var position=contents.localPosition;
            if(dragging)
            {
                float delta=current-lastY;lastY=current;
                velocity=delta/Mathf.Max(Time.deltaTime,.00001f);
                float excess=position.y<minimum?minimum-position.y:Mathf.Max(0,position.y-minimum-MaximumOffset);
                position.y+=delta/(excess>0?Mathf.Pow(Mathf.Max(1,excess),2)*15:1);
            }
            else
            {
                float edge=Mathf.Clamp(position.y,minimum,minimum+MaximumOffset);
                float acceleration=position.y==edge?0:-(position.y-edge)*500-2*Mathf.Sqrt(500)*velocity;
                velocity+=acceleration*Time.deltaTime;position.y+=velocity*Time.deltaTime;
                if(Mathf.Abs(velocity)<.01f && Mathf.Abs(acceleration)<.01f){velocity=0;position.y=Mathf.Clamp(position.y,minimum,minimum+MaximumOffset);}
            }
            contents.localPosition=position;
        }
        void FixedUpdate(){if(!dragging)velocity*=.985f;velocity=Mathf.Clamp(velocity,-250,250);}
    }
}
