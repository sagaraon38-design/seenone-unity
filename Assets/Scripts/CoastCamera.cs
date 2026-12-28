using UnityEngine;

namespace SeeNone
{
    [RequireComponent(typeof(Camera))]
    public sealed class CoastCamera : MonoBehaviour
    {
        public const string Key="SeeNone.Coast.High";
        Camera source, mirror;
        Material sea, grade;
        RenderTexture buffer;
        Transform ocean;
        Light sun;
        bool high, inside;
        float night, storm;
        int last=-10;
        public void Bind(Material water,Transform plane,Light light)
        {
            source=GetComponent<Camera>(); sea=water; ocean=plane; sun=light;
            var shader=Resources.Load<Shader>("CoastGrade");
            if(shader && shader.isSupported) grade=new Material(shader);
            Apply(PlayerPrefs.GetInt(Key,0)==1);
        }
        public void Climate(bool cave,float darkness,float rain)
        {
            inside=cave;night=darkness;storm=rain;
        }
        public void Toggle()
        {
            Apply(!high);
            PlayerPrefs.SetInt(Key,high?1:0);
            PlayerPrefs.Save();
        }
        void Apply(bool full)
        {
            high=full;
            source.allowHDR=high && SystemInfo.SupportsRenderTextureFormat(RenderTextureFormat.ARGBHalf);
            QualitySettings.shadows=ShadowQuality.All;
            QualitySettings.shadowDistance=high?52:29;
            QualitySettings.shadowCascades=high?2:0;
            QualitySettings.shadowResolution=high?ShadowResolution.High:ShadowResolution.Medium;
            sun.shadows=LightShadows.Soft;
            sun.shadowNormalBias=.34f;
            sea.SetFloat("_MirrorWeight",0);
            last=-10;
            if(!high) FreeMirror();
        }
        void FreeMirror()
        {
            if(sea){sea.SetFloat("_MirrorWeight",0);sea.SetTexture("_Mirror",null);}
            if(mirror){mirror.targetTexture=null;Destroy(mirror.gameObject);}
            if(buffer){buffer.Release();Destroy(buffer);}
            mirror=null;buffer=null;
        }
        void OnDisable(){FreeMirror();}
        void OnDestroy(){if(grade)Destroy(grade);}
        void OnPreCull()
        {
            if(!sea || !high) return;
            float y=ocean.position.y;
            if(inside || transform.position.y<y+.12f || transform.forward.y>.65f)
            {sea.SetFloat("_MirrorWeight",0);last=-10;return;}
            if(Time.frameCount-last<2)return;
            last=Time.frameCount;
            if(!mirror)
            {
                mirror=new GameObject("Gelgit yansıması").AddComponent<Camera>();
                mirror.enabled=false;
                buffer=new RenderTexture(512,Mathf.Clamp(Mathf.RoundToInt(512/source.aspect),192,512),16);
                buffer.wrapMode=TextureWrapMode.Clamp;
                buffer.Create();
            }
            mirror.CopyFrom(source);
            mirror.enabled=false;
            mirror.targetTexture=buffer;
            mirror.allowHDR=false;mirror.allowMSAA=false;
            mirror.useOcclusionCulling=false;
            mirror.depthTextureMode=DepthTextureMode.None;
            mirror.cullingMask=source.cullingMask & ~(1<<4) & ~(1<<2);
            var reflect=Matrix4x4.identity;
            reflect.m11=-1;reflect.m13=2*y;
            mirror.transform.SetPositionAndRotation(reflect.MultiplyPoint(transform.position),
                Quaternion.LookRotation(reflect.MultiplyVector(transform.forward),reflect.MultiplyVector(transform.up)));
            Matrix4x4 view=source.worldToCameraMatrix*reflect;
            mirror.worldToCameraMatrix=view;
            Vector3 normal=view.MultiplyVector(Vector3.up).normalized;
            Vector3 point=view.MultiplyPoint(Vector3.up*(y+.035f));
            mirror.projectionMatrix=source.CalculateObliqueMatrix(new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(normal,point)));
            bool old=GL.invertCulling;
            try {GL.invertCulling=!old;mirror.Render();}
            finally {GL.invertCulling=old;}
            sea.SetTexture("_Mirror",buffer);
            sea.SetMatrix("_MirrorVP",GL.GetGPUProjectionMatrix(mirror.projectionMatrix,true)*view);
            sea.SetFloat("_MirrorWeight",.83f);
        }
        void OnRenderImage(RenderTexture src,RenderTexture dst)
        {
            if(!grade || !sun){Graphics.Blit(src,dst);return;}
            Vector3 light=source.WorldToViewportPoint(transform.position-sun.transform.forward*90f);
            grade.SetVector("_LightUV",new Vector4(light.x,light.y,light.z,source.aspect));
            grade.SetVector("_Weather",new Vector4(night,storm,inside?1:0,high?1:0));
            Graphics.Blit(src,dst,grade);
        }
    }
}
