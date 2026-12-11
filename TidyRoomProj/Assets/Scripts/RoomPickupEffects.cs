using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TidyRoom
{
    public sealed partial class RoomGame
    {
        readonly List<GameObject> pickupEffects=new List<GameObject>();
        sealed class BasketBounce
        {
            public Vector3 position,scale;
            public Coroutine routine;
        }
        readonly Dictionary<Transform,BasketBounce> basketBounces=new Dictionary<Transform,BasketBounce>();

        void PlayVictoryParticles(Transform dialog)
        {
            var container=dialog.Find("Root/Particles");
            if(container)container.gameObject.SetActive(true);
            foreach(var particles in dialog.GetComponentsInChildren<ParticleSystem>(true))
            {
                if(!particles.name.StartsWith("LevelWinConfettiParticle",System.StringComparison.Ordinal))continue;
                particles.gameObject.SetActive(true);
                particles.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                particles.Play(false);
            }
        }

        void BumpBasket(Transform basket)
        {
            if(basketBounces.TryGetValue(basket,out var previous))
            {
                if(previous.routine!=null)StopCoroutine(previous.routine);
                basket.localPosition=previous.position;basket.localScale=previous.scale;
            }
            var bounce=new BasketBounce{position=basket.localPosition,scale=basket.localScale};
            float halfHeight=.5f;
            foreach(var renderer in basket.GetComponentsInChildren<SpriteRenderer>(true))
                if(renderer.name=="Box"){halfHeight=renderer.bounds.extents.y/Mathf.Abs(basket.parent.lossyScale.y);break;}
            basketBounces[basket]=bounce;
            bounce.routine=StartCoroutine(AnimateBasketBounce(basket,bounce,halfHeight));
        }
        IEnumerator AnimateBasketBounce(Transform basket,BasketBounce bounce,float halfHeight)
        {
            // ItemFlyFx.Land and its SquashBasket closure: 0.13, 0.42 seconds, three sine half-waves.
            for(float elapsed=0;basket && elapsed<.42f;elapsed+=Time.deltaTime)
            {
                float progress=elapsed/.42f;
                float response=.13f*(1-progress)*(1-progress)*Mathf.Sin(progress*Mathf.PI*3);
                basket.localScale=Vector3.Scale(bounce.scale,new Vector3(1+response,1-response,1));
                basket.localPosition=bounce.position+Vector3.down*(response*halfHeight*bounce.scale.y);
                yield return null;
            }
            if(basket){basket.localPosition=bounce.position;basket.localScale=bounce.scale;}
            basketBounces.Remove(basket);
        }

        GameObject PickupEffect(string name,Transform parent,Vector3 position,int order)
        {
            var prefab=Resources.Load<GameObject>("Views/"+name);
            if(!prefab)return null;
            var effect=Instantiate(prefab,parent,false);
            effect.name=name;
            effect.transform.position=position;
            var group=effect.GetComponent<SortingGroup>();
            if(!group)group=effect.AddComponent<SortingGroup>();
            group.sortingLayerName="UI";
            group.sortingOrder=order;
            uint seed=(uint)Random.Range(1,int.MaxValue);
            foreach(var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
            {
                particles.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                var main=particles.main;
                main.stopAction=ParticleSystemStopAction.None;
                particles.useAutoRandomSeed=false;
                particles.randomSeed=seed;
                particles.Play(false);
            }
            pickupEffects.RemoveAll(item=>!item);
            pickupEffects.Add(effect);
            return effect;
        }

        void RetirePickupEffect(GameObject effect)
        {
            if(!effect)return;
            effect.transform.SetParent(levelView,true);
            foreach(var particles in effect.GetComponentsInChildren<ParticleSystem>(true))
                particles.Stop(false,ParticleSystemStopBehavior.StopEmitting);
            StartCoroutine(ReleasePickupEffect(effect));
        }
        IEnumerator ReleasePickupEffect(GameObject effect)
        {
            if(!effect)yield break;
            var systems=effect.GetComponentsInChildren<ParticleSystem>(true);
            while(effect)
            {
                bool alive=false;
                foreach(var system in systems)if(system && system.IsAlive(false)){alive=true;break;}
                if(!alive)break;
                yield return null;
            }
            pickupEffects.Remove(effect);
            if(effect)Destroy(effect);
        }
        static void SetPickupWorldScale(GameObject effect,float size)
        {
            if(!effect)return;
            Vector3 scale=effect.transform.parent.lossyScale;
            effect.transform.localScale=new Vector3(size/scale.x,size/scale.y,size/scale.z);
        }
        void PlayBasketEntryStars(Transform basket)
        {
            var mouth=basket.Find("Mouth");
            float width=1;
            foreach(var renderer in basket.GetComponentsInChildren<SpriteRenderer>(true))
                if(renderer.name=="Box"){width=renderer.bounds.size.x;break;}
            var effect=PickupEffect("ItemFlyEnterStars",levelView,mouth.position-Vector3.up*(.084f*width),200);
            if(!effect)return;
            SetPickupWorldScale(effect,width);
            StartCoroutine(EmitBasketEntryStars(effect));
        }
        IEnumerator EmitBasketEntryStars(GameObject effect)
        {
            var layers=effect.GetComponentsInChildren<ParticleSystem>(true);
            int emitted=0;
            for(float elapsed=0;effect && emitted<4;elapsed+=Time.deltaTime)
            {
                while(emitted<4 && elapsed>=emitted*.025f)
                {
                    var parameters=new ParticleSystem.EmitParams
                    {
                        position=new Vector3(-.3f+(emitted+.2f+Random.value*.6f)*.15f,0,0),
                        applyShapeToPosition=false
                    };
                    foreach(var layer in layers)if(layer)layer.Emit(parameters,1);
                    emitted++;
                }
                yield return null;
            }
            if(effect)StartCoroutine(ReleasePickupEffect(effect));
        }
        void BurstPickupEffect(string name,Vector3 position,int order=200)
        {
            var effect=PickupEffect(name,levelView,position,order);
            if(effect)StartCoroutine(ReleasePickupEffect(effect));
        }
        void ClearPickupEffects()
        {
            foreach(var pair in basketBounces)
            {
                if(pair.Value.routine!=null)StopCoroutine(pair.Value.routine);
                if(pair.Key){pair.Key.localPosition=pair.Value.position;pair.Key.localScale=pair.Value.scale;}
            }
            basketBounces.Clear();
            foreach(var effect in pickupEffects)if(effect)Destroy(effect);
            pickupEffects.Clear();
        }
    }
}
