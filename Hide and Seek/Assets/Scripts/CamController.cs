using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public enum Cams
{
    Cam1,
    Cam2, 
    Cam3, 
    Cam4,
    Cam5,
    Off
}


public class CamController : MonoBehaviour
{

    int dead = 0;
    CamInput c;
    Cams currentCam = Cams.Off;

    [Header("Components")]
    [Tooltip("List of cameras that will be iterated through")]
    public List<Camera> cameraList = new List<Camera>();
    
    [Tooltip("Render texture that will render to the mini display")]
    public RenderTexture camTexture;
    
    [Tooltip("The mini-display UI")]
    public Canvas canvas;

    [Tooltip("The static that plays when switching between cameras")]
    public CamStaticUI camStatic;
    
    [Tooltip("The battery UI that will decrement over time")]
    public BatteryUI batteryUI;

    [Space(10)]
    [Header("Stats")]

    [Tooltip("The maximum angles the cameras can move")]
    public float cameraClamp = 45f;

    [Tooltip("The range of the laser to kill the monsters")]
    public float laserRange = 100f;

    private float rotationX;
    private float rotationY;

    [Range(1f, 50f)]
    [Tooltip("Camera Sensitivity, keep low for lower framerate")]
    public float sensitivity;

    public bool powered { get; private set; }

    [HideInInspector]
    public bool lightIsOn = false;

    private void Start()
    {
        c = GetComponent<CamInput>();
        foreach(Camera camera in cameraList)
        {
            camera.enabled = false;
        }
        canvas.worldCamera = cameraList[0];
        canvas.planeDistance = 0.1f;
        powered = false;
    }
    public void ClearCameraFeed()
    {
        for (int i = 0; i < cameraList.Count; i++)
        {
            cameraList[i].targetTexture = null;
            cameraList[i].enabled = false;
            cameraList[i].GetComponentInChildren<Light>().enabled = false;
            cameraList[i].gameObject.GetComponent<EnemyDetection>().enabled = false;
        }
        if(camTexture != null)
        {
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture.active = camTexture;
            GL.Clear(true, true, Color.black);
            RenderTexture.active = previousActive;
        }
    }
    public void ChangeRenderedCamera(Cams camera)
    {
        if (currentCam == camera)
        {
            StartCoroutine(camStatic.PowerOff());
            currentCam = Cams.Off;
            powered = false;
            return;
        }
        powered = true;
        ClearCameraFeed();
        StartCoroutine(camStatic.ActivateCamStatic());

        if ((int)camera < cameraList.Count)
        {
            cameraList[(int)camera].enabled = true;
            cameraList[(int)camera].targetTexture = camTexture;
            cameraList[(int)camera].gameObject.GetComponent<EnemyDetection>().detecting = true;
            canvas.worldCamera = cameraList[(int)camera];
            canvas.planeDistance = 1f;
            currentCam = camera;
        }
    }
    public Light FindCamLight(Cams camera)
    {
        if (cameraList[(int)camera].gameObject.GetComponentInChildren<Light>() == null)
        {
            Debug.Log("Light is missing.");
            return null;
        }
        return cameraList[(int)camera].gameObject.GetComponentInChildren<Light>();
    }

    public void ToggleLight()
    {
        if (FindCamLight(currentCam).isActiveAndEnabled)
        {
            TurnOffLight();
            return;
        }
        TurnOnLight();
    }
    public void TurnOnLight()
    {
        Debug.Log("Light On");
        Light light = FindCamLight(currentCam);
        light.enabled = true;
    }
    public void TurnOffLight()
    {
        Debug.Log("light off");
        Light light = FindCamLight(currentCam);
        light.enabled = false;
    }
    public void RotateCamera(Vector2 RotateInput)
    {
        Cams camera = currentCam;
        // Prevent trying to rotate if the cameras are currently turned off
        if (camera == Cams.Off || (int)camera >= cameraList.Count)
        {
            return;
        }

        rotationX -= RotateInput.y * sensitivity * Time.deltaTime;
        rotationY += RotateInput.x * sensitivity * Time.deltaTime;

        //rotationX = Mathf.Clamp(rotationX, -cameraClamp, cameraClamp);
        //rotationY = Mathf.Clamp(rotationY, -cameraClamp, cameraClamp);

        cameraList[(int)camera].transform.localRotation = Quaternion.Euler(rotationX, rotationY, 0f);
    }

    public void FireCameraLaser()
    {
        if (currentCam == Cams.Off || (int)currentCam >= cameraList.Count) return;

        Camera cam = cameraList[(int)currentCam];
        Vector3 origin = cam.transform.position;
        Vector3 direction = cam.transform.forward;

        RaycastHit hit;
        Debug.DrawRay(origin, direction * laserRange, Color.red);
        if (Physics.Raycast(origin, direction, out hit, laserRange) && hit.transform.TryGetComponent<Enemy>(out Enemy enemy))
        {
            Debug.Log("Hit!");
            enemy.Die();
            dead++;
            if(dead > 4)
            {
                SceneManager.LoadScene("Win");
            }
        }
    }
    
    void Update()
    {
        bool hasBattery = batteryUI.Battery > 0;
        
        if (hasBattery)
        {
            // Camera has battery
            return;

            if (c.Cam1)
            {
                ChangeRenderedCamera(Cams.Cam1);
            }
            if(c.Cam2)
            {
                ChangeRenderedCamera(Cams.Cam2);
            }
            if (c.Cam3)
            {
                ChangeRenderedCamera(Cams.Cam3);
            }
            if (c.Cam4)
            {
                ChangeRenderedCamera(Cams.Cam4);
            }
            if (c.Cam5)
            {
                ChangeRenderedCamera(Cams.Cam5);
            }
            if (c.Fire)
            {
                FireCameraLaser();
            }
            if (currentCam != Cams.Off)
            {
                if (c.Flashlight && !lightIsOn)
                {
                    TurnOnLight();
                    lightIsOn = true;
                }
                else if (!c.Flashlight && lightIsOn)
                {
                    TurnOffLight();
                    lightIsOn = false;
                }
            }
            RotateCamera(c.RotateInput);
        }
        else
        {
            ClearCameraFeed();
        }

    }

}
