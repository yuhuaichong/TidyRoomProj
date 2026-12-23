using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace LxHdCode
{
    public sealed partial class ChamberSession
    {
        readonly List<GameObject> gatherVisuals=new List<GameObject>();
        sealed class ContainerBounce
        {
            public Vector3 position,scale;
            public Coroutine routine;
        }
        readonly Dictionary<Transform,ContainerBounce> containerBounces=new Dictionary<Transform,ContainerBounce>();

        void RunVictoryParticles(Transform popupEntry)
        {
            var containerEntryEntry=popupEntry.Find("Root/Particles");
            if(containerEntryEntry)containerEntryEntry.gameObject.SetActive(true);
            foreach(var particlesEntry in popupEntry.GetComponentsInChildren<ParticleSystem>(true))
            {
                if(!particlesEntry.name.StartsWith("LevelWinConfettiParticle",System.StringComparison.Ordinal))continue;
                particlesEntry.gameObject.SetActive(true);
                particlesEntry.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                particlesEntry.Play(false);
            }
        }

        void BumpContainer(Transform containerEntry)
        {
            if(containerBounces.TryGetValue(containerEntry,out var priorEntry))
            {
                if(priorEntry.routine!=null)StopCoroutine(priorEntry.routine);
                containerEntry.localPosition=priorEntry.position;containerEntry.localScale=priorEntry.scale;
            }
            var bounceEntry=new ContainerBounce{position=containerEntry.localPosition,scale=containerEntry.localScale};
            float halfAltitude=.5f;
            foreach(var rendererEntry in containerEntry.GetComponentsInChildren<SpriteRenderer>(true))
                if(rendererEntry.name=="Box"){halfAltitude=rendererEntry.bounds.extents.y/Mathf.Abs(containerEntry.parent.lossyScale.y);break;}
            containerBounces[containerEntry]=bounceEntry;
            bounceEntry.routine=StartCoroutine(TweenContainerBounce(containerEntry,bounceEntry,halfAltitude));
        }
        IEnumerator TweenContainerBounce(Transform containerEntry,ContainerBounce bounceEntry,float halfAltitude)
        {
            // ItemFlyFx.Land and its SquashBasket closure: 0.13, 0.42 seconds, three sine half-waves.
            for(float passedEntry=0;containerEntry && passedEntry<.42f;passedEntry+=Time.deltaTime)
            {
                float advance=passedEntry/.42f;
                float reply=.13f*(1-advance)*(1-advance)*Mathf.Sin(advance*Mathf.PI*3);
                containerEntry.localScale=Vector3.Scale(bounceEntry.scale,new Vector3(1+reply,1-reply,1));
                containerEntry.localPosition=bounceEntry.position+Vector3.down*(reply*halfAltitude*bounceEntry.scale.y);
                yield return null;
            }
            if(containerEntry){containerEntry.localPosition=bounceEntry.position;containerEntry.localScale=bounceEntry.scale;}
            containerBounces.Remove(containerEntry);
        }

        GameObject GatherEffect(string titleEntry,Transform ownerEntryEntry,Vector3 location,int demand)
        {
            var templateEntry=Resources.Load<GameObject>("Views/"+titleEntry);
            if(!templateEntry)return null;
            var effectEntry=Instantiate(templateEntry,ownerEntryEntry,false);
            effectEntry.name=titleEntry;
            effectEntry.transform.position=location;
            var groupEntryEntry=effectEntry.GetComponent<SortingGroup>();
            if(!groupEntryEntry)groupEntryEntry=effectEntry.AddComponent<SortingGroup>();
            groupEntryEntry.sortingLayerName="UI";
            groupEntryEntry.sortingOrder=demand;
            uint seedEntry=(uint)Random.Range(1,int.MaxValue);
            foreach(var particlesEntry in effectEntry.GetComponentsInChildren<ParticleSystem>(true))
            {
                particlesEntry.Stop(false,ParticleSystemStopBehavior.StopEmittingAndClear);
                var mainEntry=particlesEntry.main;
                mainEntry.stopAction=ParticleSystemStopAction.None;
                particlesEntry.useAutoRandomSeed=false;
                particlesEntry.randomSeed=seedEntry;
                particlesEntry.Play(false);
            }
            gatherVisuals.RemoveAll(objectEntry=>!objectEntry);
            gatherVisuals.Add(effectEntry);
            return effectEntry;
        }

        void RetireGatherEffect(GameObject effectEntry)
        {
            if(!effectEntry)return;
            effectEntry.transform.SetParent(levelView,true);
            foreach(var particlesEntry in effectEntry.GetComponentsInChildren<ParticleSystem>(true))
                particlesEntry.Stop(false,ParticleSystemStopBehavior.StopEmitting);
            StartCoroutine(FreeGatherEffect(effectEntry));
        }
        IEnumerator FreeGatherEffect(GameObject effectEntry)
        {
            if(!effectEntry)yield break;
            var systemsEntry=effectEntry.GetComponentsInChildren<ParticleSystem>(true);
            while(effectEntry)
            {
                bool aliveEntry=false;
                foreach(var systemEntry in systemsEntry)if(systemEntry && systemEntry.IsAlive(false)){aliveEntry=true;break;}
                if(!aliveEntry)break;
                yield return null;
            }
            gatherVisuals.Remove(effectEntry);
            if(effectEntry)Destroy(effectEntry);
        }
        static void AssignGatherSceneSize(GameObject effectEntry,float extent)
        {
            if(!effectEntry)return;
            Vector3 sizeEntry=effectEntry.transform.parent.lossyScale;
            effectEntry.transform.localScale=new Vector3(extent/sizeEntry.x,extent/sizeEntry.y,extent/sizeEntry.z);
        }
        void RunContainerElementStars(Transform containerEntry)
        {
            var mouthEntry=containerEntry.Find("Mouth");
            float breadth=1;
            foreach(var rendererEntry in containerEntry.GetComponentsInChildren<SpriteRenderer>(true))
                if(rendererEntry.name=="Box"){breadth=rendererEntry.bounds.size.x;break;}
            var effectEntry=GatherEffect("ItemFlyEnterStars",levelView,mouthEntry.position-Vector3.up*(.084f*breadth),200);
            if(!effectEntry)return;
            AssignGatherSceneSize(effectEntry,breadth);
            StartCoroutine(EmitContainerElementStars(effectEntry));
        }
        IEnumerator EmitContainerElementStars(GameObject effectEntry)
        {
            var layersEntry=effectEntry.GetComponentsInChildren<ParticleSystem>(true);
            int emittedEntry=0;
            for(float passedEntry=0;effectEntry && emittedEntry<4;passedEntry+=Time.deltaTime)
            {
                while(emittedEntry<4 && passedEntry>=emittedEntry*.025f)
                {
                    var parametersEntry=new ParticleSystem.EmitParams
                    {
                        position=new Vector3(-.3f+(emittedEntry+.2f+Random.value*.6f)*.15f,0,0),
                        applyShapeToPosition=false
                    };
                    foreach(var layerEntry in layersEntry)if(layerEntry)layerEntry.Emit(parametersEntry,1);
                    emittedEntry++;
                }
                yield return null;
            }
            if(effectEntry)StartCoroutine(FreeGatherEffect(effectEntry));
        }
        void BurstGatherEffect(string titleEntry,Vector3 location,int demand=200)
        {
            var effectEntry=GatherEffect(titleEntry,levelView,location,demand);
            if(effectEntry)StartCoroutine(FreeGatherEffect(effectEntry));
        }
        void ResetGatherVisuals()
        {
            foreach(var pairEntryEntry in containerBounces)
            {
                if(pairEntryEntry.Value.routine!=null)StopCoroutine(pairEntryEntry.Value.routine);
                if(pairEntryEntry.Key){pairEntryEntry.Key.localPosition=pairEntryEntry.Value.position;pairEntryEntry.Key.localScale=pairEntryEntry.Value.scale;}
            }
            containerBounces.Clear();
            foreach(var effectEntry in gatherVisuals)if(effectEntry)Destroy(effectEntry);
            gatherVisuals.Clear();
        }
    }
}
