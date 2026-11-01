using UnityEngine;

// Reference panorama stays tied to one projection. Interior cameras remain the original 3D views.
public class ReferenceEnvironmentView : MonoBehaviour
{
    public BuildingPreview building;
    public GameObject environment;
    public GameObject referenceExterior;
    public bool artwork=true;
    public Camera referenceCamera;
    public Vector3 referencePosition;
    public Quaternion referenceRotation;
    public float referenceFov = 33;
    public bool interior;
    public void ResetView()
    {
        interior=false; environment.SetActive(true); building.enabled=false;
        if(!environment.transform.Find("Reference viewport matte")) {
            var matte=new GameObject("Reference viewport matte");matte.transform.SetParent(environment.transform);
            var background=matte.AddComponent<Camera>();background.depth=referenceCamera.depth-100;
            background.clearFlags=CameraClearFlags.SolidColor;background.backgroundColor=Color.black;
            background.cullingMask=0;background.useOcclusionCulling=false;
        }
        referenceCamera.transform.SetPositionAndRotation(referencePosition,referenceRotation);
        referenceCamera.fieldOfView=referenceFov;
        building.SetMode(0); artwork=true; ApplyExteriorMode();
    }
    public void OpenRoom(int index)
    {
        interior=true; environment.SetActive(false); building.enabled=false; building.SetMode(0);
        referenceCamera.rect=new Rect(0,0,1,1); building.SetView(index);
    }
    public void ApplyExteriorMode()
    {
        referenceExterior.SetActive(artwork); building.meshRoot.SetActive(!artwork);
    }
    public void SetPhysicalExterior(bool physical)
    {
        ResetView();artwork=!physical;ApplyExteriorMode();
    }
    void Start(){ResetView();}
    void Update()
    {
        if(Input.GetKeyDown(KeyCode.Home)||Input.GetKeyDown(KeyCode.Escape))ResetView();
        if(!interior) {
            // Keep the source aspect and a fixed optical center: zoom cannot expose unseen image edges.
            float a=(float)Screen.width/Mathf.Max(1,Screen.height), target=1671f/941f;
            referenceCamera.rect=a>target?new Rect((1-target/a)*.5f,0,target/a,1):new Rect(0,(1-a/target)*.5f,1,a/target);
            if(Input.mousePosition.y<Screen.height-60)
                referenceCamera.fieldOfView=Mathf.Clamp(referenceCamera.fieldOfView-Input.mouseScrollDelta.y*.6f,27,referenceFov);
        }
    }
    void OnGUI()
    {
        if(!interior) {
            // Camera viewport clearing leaves pixels outside the viewport untouched.
            // Cover those areas so a previous room cannot remain visible in the bars.
            float a=(float)Screen.width/Mathf.Max(1,Screen.height), target=1671f/941f;
            if(a>target) {
                float w=(Screen.width-Screen.height*target)*.5f;
                GUI.DrawTexture(new Rect(0,0,w,Screen.height),Texture2D.blackTexture);
                GUI.DrawTexture(new Rect(Screen.width-w,0,w,Screen.height),Texture2D.blackTexture);
            } else {
                float h=(Screen.height-Screen.width/target)*.5f;
                GUI.DrawTexture(new Rect(0,0,Screen.width,h),Texture2D.blackTexture);
                GUI.DrawTexture(new Rect(0,Screen.height-h,Screen.width,h),Texture2D.blackTexture);
            }
        }
        GUILayout.BeginArea(new Rect(14,14,1060,42)); GUILayout.BeginHorizontal();
        if(GUILayout.Button("Reference layout / 2.5D",GUILayout.Width(170),GUILayout.Height(30)))ResetView();
        if(GUILayout.Button("3D building + scenery",GUILayout.Width(160),GUILayout.Height(30)))SetPhysicalExterior(true);
        string[] ids={"101","102","201","202","301","302"};
        for(int i=0;i<ids.Length;i++) if(GUILayout.Button(ids[i],GUILayout.Width(48),GUILayout.Height(30)))OpenRoom(i);
        GUILayout.EndHorizontal(); GUILayout.EndArea();
    }
}
