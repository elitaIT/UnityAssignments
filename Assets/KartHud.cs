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
        GUI.Label(r,$"{kart.Engine.Rpm:F0} RPM    |    {kart.DisplayTorque:F1} N·m",line);r.y+=27;
        GUI.Label(r,$"Rear longitudinal   {kart.RearLongitudinal:+0;-0;0} N",line);r.y+=27;
        GUI.Label(r,$"Front lateral            {kart.FrontLateral:+0;-0;0} N",line);r.y+=27;
        var s=kart.LateralSpeeds;
        GUI.Label(r,$"Lateral slip (m/s): FL {s[0]:+0.0;-0.0;0}  FR {s[1]:+0.0;-0.0;0}",muted);r.y+=21;
        GUI.Label(r,$"                         RL {s[2]:+0.0;-0.0;0}  RR {s[3]:+0.0;-0.0;0}",muted);r.y+=24;
        GUI.Label(r,kart.Handbrake?"HANDBRAKE  /  rear grip reduced":"WASD / Stick  •  Space / A (pad)  •  R reset  •  F1",kart.Handbrake?tag:muted);
        GUI.Label(new Rect(30,283,390,24),"F2  /  Change lesson     Current: " + kart.Lesson,muted);
        if(kart.Lesson!=KartLesson.Final)
        {
            Panel(new Rect(16,310,410,kart.Lesson==KartLesson.SuspensionAero?167:83));
            Rect lab=new Rect(30,317,389,24);
            if(kart.Lesson==KartLesson.Chassis)
            {
                GUI.Label(lab,"Static tire loads: steering moves, engine disabled",line); lab.y+=23;
                GUI.Label(lab,$"FL {kart.StaticLoad(0):F0} N  FR {kart.StaticLoad(1):F0} N   RL {kart.StaticLoad(2):F0} N  RR {kart.StaticLoad(3):F0} N",muted);
            }
            else if(kart.Lesson==KartLesson.Tires || kart.Lesson==KartLesson.Engine)
            {
                GUI.Label(lab,kart.Lesson==KartLesson.Tires?"Constant torque + tire friction circle":"Torque curve + flywheel + RPM limiter",line);lab.y+=23;
                GUI.Label(lab,"W gas  /  S brake  /  A-D steering  /  no handbrake in this lesson",muted);
            }
            else
            {
                var a=kart.aero; var sLab=kart.suspension;
                GUI.Label(lab,"Suspension and aerodynamic load",line);lab.y+=23;
                GUI.Label(lab,$"Spring compression cm: FL {sLab.Compression(0)*100:F1}  FR {sLab.Compression(1)*100:F1}  RL {sLab.Compression(2)*100:F1}  RR {sLab.Compression(3)*100:F1}",muted);lab.y+=22;
                GUI.Label(lab,$"Drag {a.Drag:F0} N  |  Wing {a.Wing:F0} N  |  Ground {a.GroundEffect:F0} N",muted);lab.y+=22;
                GUI.Label(lab,$"Clearance {a.RideHeight:F2} m  |  Wing {a.wingAngleDeg:F0} deg  |  Drag area {a.frontalArea:F1} m2",muted);lab.y+=22;
                GUI.Label(lab,$"F3 Anti-roll {(kart.AntiRoll?"ON":"OFF")}  /  F4 Ground effect {(kart.GroundEffectEnabled?"ON":"OFF")}",muted);lab.y+=21;
                GUI.Label(lab,"F5 Wing angle  /  F6 Drag area  /  Yellow bump ahead",muted);
            }
        }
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
