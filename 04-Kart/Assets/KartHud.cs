using UnityEngine;
public sealed class KartHud : MonoBehaviour
{
    public KartController kart;
    GUIStyle title,line,muted,tag;
    static readonly Color Ink=new Color(.025f,.045f,.055f,.94f);
    void Setup()
    {
        if(title!=null)return;
        title=new GUIStyle(GUI.skin.label){fontSize=24,fontStyle=FontStyle.Bold};
        line=new GUIStyle(GUI.skin.label){fontSize=18};
        muted=new GUIStyle(GUI.skin.label){fontSize=14};
        tag=new GUIStyle(line){fontStyle=FontStyle.Bold};
        title.normal.textColor=new Color(.53f,1f,.77f); line.normal.textColor=Color.white;
        muted.normal.textColor=new Color(.71f,.79f,.83f); tag.normal.textColor=new Color(1f,.72f,.28f);
    }
    void Panel(Rect r){var old=GUI.color;GUI.color=Ink;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
    void OnGUI()
    {
        if(kart==null || kart.Body==null)return; Setup();
        float scale=Mathf.Min(1,Screen.width/560f); GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(scale,scale,1));
        Panel(new Rect(16,16,410,262));
        Rect r=new Rect(30,25,389,28);
        GUI.Label(r,"04  /  KARTING LAB",title); r.y+=39;
        GUI.Label(r,$"{kart.Speed:F2} m/s   |   {kart.Speed*3.6f:F1} km/h",line);r.y+=27;
        GUI.Label(r,$"{kart.Engine.Rpm:F0} RPM    |    {kart.Engine.Torque:F1} N·m",line);r.y+=27;
        GUI.Label(r,$"Rear longitudinal   {kart.RearLongitudinal:+0;-0;0} N",line);r.y+=27;
        GUI.Label(r,$"Front lateral            {kart.FrontLateral:+0;-0;0} N",line);r.y+=27;
        var s=kart.LateralSpeeds;
        GUI.Label(r,$"Lateral slip (m/s): FL {s[0]:+0.0;-0.0;0}  FR {s[1]:+0.0;-0.0;0}",muted);r.y+=21;
        GUI.Label(r,$"                         RL {s[2]:+0.0;-0.0;0}  RR {s[3]:+0.0;-0.0;0}",muted);r.y+=24;
        GUI.Label(r,kart.Handbrake?"HANDBRAKE  /  rear grip reduced":"WASD / Stick  •  Space / A (pad)  •  R reset  •  F1",kart.Handbrake?tag:muted);
        if(kart.SettingsVisible)
        {
            GUILayout.BeginArea(new Rect(440,16,300,370),GUI.skin.box);
            GUILayout.Label("Kart setup",title);
            var c=kart.config;
            c.friction=Slider("Friction μ",c.friction,.3f,1.8f);
            c.frontStiffness=Slider("Front cornering stiffness",c.frontStiffness,100,900);
            c.rearStiffness=Slider("Rear cornering stiffness",c.rearStiffness,100,900);
            c.frontWeight=Slider("Front weight share",c.frontWeight,.30f,.70f);
            c.maxSteerAngle=Slider("Maximum steering",c.maxSteerAngle,8,36);
            c.maxRpm=Slider("Maximum RPM",c.maxRpm,3000,9000);
            c.flywheelInertia=Slider("Flywheel inertia",c.flywheelInertia,.04f,1f);
            c.gearRatio=Slider("Gear ratio",c.gearRatio,4,14);
            c.wheelRadius=Slider("Wheel radius",c.wheelRadius,.18f,.32f);
            GUILayout.EndArea();
        }
    }
    static float Slider(string label,float x,float min,float max){GUILayout.Label(label+": "+x.ToString("0.##"));return GUILayout.HorizontalSlider(x,min,max);}
}
