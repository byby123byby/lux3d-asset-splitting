using UnityEngine;

public class BuildingPreview : MonoBehaviour
{
    [System.Serializable] public class RoomView
    {
        public int id;
        public Vector3 position, target;
        public float fieldOfView = 80;
    }
    public RoomView[] assembledRoomViews = new RoomView[0];
    public GameObject meshRoot, gaussianFull, gaussianExterior;
    public Camera viewCamera;
    public Vector3 target = new Vector3(0,5.2f,0);
    public int mode;
    public float axisX = -1;
    public string currentView = "Exterior";
    readonly string[] rooms = {"101 Workshop", "102 Shop", "201 Kitchen", "202 Washroom", "301 Bedroom", "302 Infirmary"};
    readonly Vector3[] positions = {new(-2.30f,2.65f,1.00f),new(3.5f,1.8f,-2.4f),new(-3.3f,5.1f,-2.3f),new(3.5f,4.3f,-2.4f),new(-3.35f,8.15f,-1.15f),new(3.5f,7.2f,-2.4f)};
    readonly Vector3[] targets = {new(-2.40f,2.10f,-1.70f),new(2,1.7f,-.2f),new(-1.7f,5,1.3f),new(2,4.2f,-.4f),new(-1.7f,8.13f,.9f),new(2,7.1f,-.5f)};
    public Vector3 Map(Vector3 p) => new Vector3(p.x * axisX,p.y,p.z);
    public void SetView(int index)
    {
        viewCamera.fieldOfView=index<0?42:(index==0?86:75);
        if (index < 0) { viewCamera.transform.position=Map(new Vector3(13,12,19)); target=new Vector3(0,5.2f,0);currentView="Exterior"; }
        else {
            int id=new[]{101,102,201,202,301,302}[index];
            RoomView roomView=System.Array.Find(assembledRoomViews,v=>v.id==id);
            viewCamera.transform.position=roomView!=null?roomView.position:Map(positions[index]);
            target=roomView!=null?roomView.target:Map(targets[index]);
            if(roomView!=null)viewCamera.fieldOfView=roomView.fieldOfView;
            bool placed=index==0 || (meshRoot && meshRoot.transform.Find("Room "+id+" - repository assembly"));
            currentView=rooms[index]+(placed?" / available assets placed":" / awaiting assembly");
            SetMode(0);
        }
        viewCamera.transform.LookAt(target);
    }
    public void SetWallCloseup()
    {
        SetMode(0);viewCamera.fieldOfView=34;
        viewCamera.transform.position=Map(new Vector3(-4.8f,9,7.5f));
        target=Map(new Vector3(-2.4f,8.15f,1.30f));viewCamera.transform.LookAt(target);currentView="Wall brushwork / v3";
    }
    public void SetMode(int value)
    {
        mode=value;
        if(meshRoot)meshRoot.SetActive(value!=1);
        if(gaussianFull)gaussianFull.SetActive(value==1);
        if(gaussianExterior)gaussianExterior.SetActive(value==2);
    }
    void Start(){SetMode(mode);}
    void Update()
    {
        if (!viewCamera) return;
        float uiScale=Mathf.Max(1,Screen.height/900f);
        bool overGUI=Input.mousePosition.x < 250*uiScale && Input.mousePosition.y > Screen.height-500*uiScale;
        if(!overGUI && (Input.GetMouseButton(0)||Input.GetMouseButton(1)))
        {
            if(Input.GetMouseButton(1))
            {
                var e=viewCamera.transform.eulerAngles;e.x-=Input.GetAxis("Mouse Y")*2;e.y+=Input.GetAxis("Mouse X")*2;e.z=0;viewCamera.transform.rotation=Quaternion.Euler(e);target=viewCamera.transform.position+viewCamera.transform.forward*3;
            }
            else
            {
                viewCamera.transform.RotateAround(target,Vector3.up,Input.GetAxis("Mouse X")*3);
                viewCamera.transform.RotateAround(target,viewCamera.transform.right,-Input.GetAxis("Mouse Y")*3);
            }
        }
        float scroll=Input.mouseScrollDelta.y;
        if(!overGUI && Mathf.Abs(scroll)>.001f)viewCamera.transform.position+=viewCamera.transform.forward*scroll*.5f;
        if(Input.GetMouseButton(1))
        {
            float speed=(Input.GetKey(KeyCode.LeftShift)?6:2)*Time.deltaTime;
            Vector3 d=viewCamera.transform.right*Input.GetAxis("Horizontal")+viewCamera.transform.forward*Input.GetAxis("Vertical");
            if(Input.GetKey(KeyCode.Q))d-=Vector3.up;if(Input.GetKey(KeyCode.E))d+=Vector3.up;
            viewCamera.transform.position+=d*speed;target+=d*speed;
        }
        if(Input.GetKeyDown(KeyCode.Home))SetView(-1);
    }
    void OnGUI()
    {
        float scale=Mathf.Max(1,Screen.height/900f);GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
        GUILayout.BeginArea(new Rect(16,16,224,480),GUI.skin.box);
        GUILayout.Label("LUX / MAIN BUILDING",new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold});
        GUILayout.Label("Brushwork v3 / mesh");
        if(GUILayout.Button("Exterior / reset",GUILayout.Height(28)))SetView(-1);
        for(int i=0;i<rooms.Length;i++)if(GUILayout.Button(rooms[i]+"  >",GUILayout.Height(26)))SetView(i);
        if(GUILayout.Button("Wall brushwork / close-up",GUILayout.Height(28)))SetWallCloseup();
        GUILayout.Space(8);GUILayout.Label("Representation");
        if(GUILayout.Button((mode==0?"[x] ":"")+"Mesh + PBR"))SetMode(0);
        if(GUILayout.Button((mode==1?"[x] ":"")+"LUX Gaussian"))SetMode(1);
        if(GUILayout.Button((mode==2?"[x] ":"")+"Hybrid / approximate alignment"))SetMode(2);
        GUILayout.Space(6);GUILayout.Label("Drag: orbit  |  Wheel: zoom\nRMB + WASD: fly  |  Q/E: down/up");
        GUILayout.EndArea();
        GUI.Label(new Rect(260,20,650,30),currentView);
    }
}
