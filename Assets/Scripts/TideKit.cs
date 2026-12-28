using UnityEngine;
using System.IO;
using System.Collections.Generic;
namespace SeeNone
{
    internal static class TideKit
    {
        static readonly Dictionary<string,Mesh> meshes = new Dictionary<string,Mesh>();
        static readonly Dictionary<string,Material[]> skins = new Dictionary<string,Material[]>();
        static readonly Material[] library = new Material[4];
        static Material Surface(int slot)
        {
            if(library[slot]) return library[slot];
            string prefix=new[]{"Canvas","Plank","Alloy","CoastalRock"}[slot];
            var m=new Material(Resources.Load<Shader>("TideKit/Patina")){name="SeeNone "+prefix};
            m.mainTexture=Resources.Load<Texture2D>("Props/"+prefix+"Color");
            m.SetTexture("_BumpMap",Resources.Load<Texture2D>("Props/"+prefix+"Normal"));
            m.SetTexture("_ARM",Resources.Load<Texture2D>("Ground/"+(slot==3?"Stone":prefix)+"ARM"));
            m.SetFloat("_Wear",new[]{.06f,.13f,.69f,.37f}[slot]);
            library[slot]=m;
            return m;
        }
        static Mesh Read(string id)
        {
            if(meshes.TryGetValue(id,out Mesh found) && found) return found;
            var bytes=Resources.Load<TextAsset>("TideKit/"+id).bytes;
            if(bytes.Length%48!=0 || bytes.Length==0) throw new InvalidDataException(id);
            int n=bytes.Length/16;
            var p=new Vector3[n]; var c=new Color32[n]; var uv=new Vector2[n]; var groups=new List<int>[4];
            using(var r=new BinaryReader(new MemoryStream(bytes)))
            for(int j=0;j<n;j++){
                p[j]=new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
                c[j]=new Color32(r.ReadByte(),r.ReadByte(),r.ReadByte(),r.ReadByte());
                int slot=c[j].a;
                c[j].a=(byte)(slot==255?255:0);
                if(slot==255)slot=0;
                if(slot>=groups.Length)throw new InvalidDataException(id);
                if(groups[slot]==null)groups[slot]=new List<int>();
                groups[slot].Add(j);
                if(j%3!=2) continue;
                Vector3 normal=Vector3.Cross(p[j-1]-p[j-2],p[j]-p[j-2]).normalized;
                Vector3 u=Vector3.Cross(normal,Mathf.Abs(normal.y)>.88f?Vector3.right:Vector3.up).normalized;
                Vector3 v=Vector3.Cross(normal,u);
                for(int k=j-2;k<=j;k++) uv[k]=new Vector2(Vector3.Dot(p[k],u),Vector3.Dot(p[k],v))*2.8f;
            }
            var m=new Mesh{name=id,vertices=p,colors32=c,uv=uv};
            var mats=new List<Material>();
            foreach(var group in groups) if(group!=null)mats.Add(Surface(System.Array.IndexOf(groups,group)));
            skins[id]=mats.ToArray();
            m.subMeshCount=mats.Count;
            int part=0;
            foreach(var group in groups) if(group!=null)m.SetTriangles(group,part++);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            meshes[id]=m;
            return m;
        }
        internal static Transform Put(string id,Transform parent,Vector3 pos,bool held=false)
        {
            var t=new GameObject(id).transform;
            t.SetParent(parent,false);t.localPosition=pos;
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=Read(id);
            var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterials=skins[id];
            if(held) r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return t;
        }
    }
    internal sealed partial class IslandArt
    {
        Transform lid, treasure, beast, palm, prize;
        readonly Transform[] legs=new Transform[4];
        float showTime;
        public void RestoreChest(bool open)
        {
            lid.localRotation=Quaternion.Euler(open?103f:0f,0,0);
            treasure.gameObject.SetActive(!open);
            showTime=0;
            if(palm) palm.gameObject.SetActive(false);
        }
        public void Inspect(Transform view,string id)
        {
            if(!palm) palm=TideKit.Put("Palm",view,Vector3.zero,true);
            if(prize) Object.Destroy(prize.gameObject);
            prize=TideKit.Put(id,palm,new Vector3(.035f,.045f,0),true);
            prize.localScale=Vector3.one*.55f;
            palm.gameObject.SetActive(true); showTime=1.45f;
        }
        public void AnimateKit(float dt, SurvivalState s)
        {
            lid.localRotation=Quaternion.RotateTowards(lid.localRotation,Quaternion.Euler(s.key>0?103f:0,0,0),dt*160f);
            treasure.gameObject.SetActive(s.key==0);
            if(showTime>0){
                showTime=Mathf.Max(0,showTime-dt);
                palm.localPosition=new Vector3(-.15f,-.155f-.32f*Mathf.Clamp01(1-Mathf.Min(showTime,1.45f-showTime)*4),.43f);
                palm.localRotation=Quaternion.Euler(-16,12,6);
                if(showTime<=0)palm.gameObject.SetActive(false);
            }
            if(beast.gameObject.activeSelf)
                for(int i=0;i<4;i++)legs[i].localRotation=Quaternion.Euler(Mathf.Sin(s.time*9f+(i==0||i==3?0:Mathf.PI))*17,0,0);
        }
    }
}
