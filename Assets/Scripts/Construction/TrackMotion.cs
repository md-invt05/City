using UnityEngine;
namespace CityLab.Construction
{
    // Visual belt links, no Rigidbody/Collider per link. Actual chassis displacement
    // drives both belts, including opposite motion during an on-the-spot turn.
    public sealed class TrackMotion:MonoBehaviour
    {
        public ConstructionMachine machine;
        public Transform[] left,right;
        public float side=1.12f,centerY=.65f,centerZ,radius=.61f,halfStraight=1.87f;
        public float LeftTravel{get;private set;}
        public float RightTravel{get;private set;}
        Vector3 previous;float previousYaw;
        Matrix4x4[] matrices;Mesh linkMesh;Material linkMaterial;bool instanced;
        void Start()
        {
            instanced=SystemInfo.supportsInstancing;
            if(!instanced)return;
            matrices=new Matrix4x4[left.Length+right.Length];linkMesh=left[0].GetComponent<MeshFilter>().sharedMesh;linkMaterial=left[0].GetComponent<MeshRenderer>().sharedMaterial;
            foreach(var link in left)link.GetComponent<MeshRenderer>().enabled=false;
            foreach(var link in right)link.GetComponent<MeshRenderer>().enabled=false;
        }
        void OnEnable(){previous=machine.transform.position;previousYaw=machine.transform.eulerAngles.y;}
        void LateUpdate()
        {
            var p=machine.transform.position;float yaw=machine.transform.eulerAngles.y;
            var delta=p-previous;float angle=Mathf.DeltaAngle(previousYaw,yaw)*Mathf.Deg2Rad;
            previous=p;previousYaw=yaw;
            if(machine.scope&&machine.scope.Paused)return;
            if(delta.magnitude<2&&Mathf.Abs(angle)<.5f)
            {
                float distance=Vector3.Dot(delta,machine.transform.forward);
                LeftTravel+=distance+angle*side;RightTravel+=distance-angle*side;
            }
            Refresh();
            if(instanced)
            {
                for(int i=0;i<left.Length;i++)matrices[i]=left[i].localToWorldMatrix;
                for(int i=0;i<right.Length;i++)matrices[left.Length+i]=right[i].localToWorldMatrix;
                var parameters=new RenderParams(linkMaterial){worldBounds=new Bounds(machine.transform.position,Vector3.one*12),shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On,receiveShadows=true,layer=gameObject.layer};
                Graphics.RenderMeshInstanced(parameters,linkMesh,0,matrices);
            }
        }
        public void Refresh(){Belt(left,-side,LeftTravel);Belt(right,side,RightTravel);}
        void Belt(Transform[] links,float x,float travel)
        {
            float straight=2*halfStraight,arc=Mathf.PI*radius,length=2*(straight+arc);
            for(int i=0;i<links.Length;i++)
            {
                float d=Mathf.Repeat(i*length/links.Length+travel,length),y,z;Vector3 tangent;
                if(d<straight){y=centerY+radius;z=-halfStraight+d;tangent=Vector3.forward;}
                else if((d-=straight)<arc){float a=d/radius;y=centerY+radius*Mathf.Cos(a);z=halfStraight+radius*Mathf.Sin(a);tangent=new Vector3(0,-Mathf.Sin(a),Mathf.Cos(a));}
                else if((d-=arc)<straight){y=centerY-radius;z=halfStraight-d;tangent=Vector3.back;}
                else {float a=(d-straight)/radius;y=centerY-radius*Mathf.Cos(a);z=-halfStraight-radius*Mathf.Sin(a);tangent=new Vector3(0,Mathf.Sin(a),-Mathf.Cos(a));}
                links[i].localPosition=new Vector3(x,y,z+centerZ);
                links[i].localRotation=Quaternion.LookRotation(tangent,new Vector3(0,tangent.z,-tangent.y));
            }
        }
    }
}
