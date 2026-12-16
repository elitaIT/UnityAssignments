using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace SimulationCourse
{
    [DisallowMultipleComponent]
    public sealed class GimbalComparison : MonoBehaviour
    {
        [SerializeField] Transform yawPivot, pitchPivot, rollPivot, quaternionArrow;
        [SerializeField] LineRenderer leftYaw, leftRoll, rightYaw, rightRoll;
        [SerializeField, Min(1)] float degreesPerSecond=60;
        [SerializeField, Min(.1f)] float axisLength=1.65f;
        Quaternion orientation;
        float yaw, pitch, roll;
        bool resetZeroWasHeld, resetNinetyWasHeld;

        static readonly Color Red=new Color(1f,.32f,.37f);
        static readonly Color Blue=new Color(.27f,.70f,1f);
        static readonly Color Mint=new Color(.40f,.97f,.78f);
        public float Pitch => pitch;
        public Quaternion LeftRotation => rollPivot.rotation;
        public Quaternion RightRotation => quaternionArrow.rotation;
        public Quaternion Orientation => orientation;
        public float LeftAxisDot => Vector3.Dot(Vector3.up,rollPivot.forward);
        public float RightAxisDot => Vector3.Dot(quaternionArrow.up,quaternionArrow.forward);

        public void Wire(Transform yawFrame,Transform pitchFrame,Transform rollFrame,Transform right,
            LineRenderer ly,LineRenderer lr,LineRenderer ry,LineRenderer rr)
        {
            yawPivot=yawFrame; pitchPivot=pitchFrame; rollPivot=rollFrame; quaternionArrow=right;
            leftYaw=ly; leftRoll=lr; rightYaw=ry; rightRoll=rr;
        }

        void Awake()
        {
            if(!yawPivot || !pitchPivot || !rollPivot || !quaternionArrow)
            {
                Debug.LogError("Comparison requires yaw, pitch, roll and right-arrow references.",this);
                enabled=false;
                return;
            }
            ResetToPitch(0);
        }

        public void ResetToPitch(float degrees)
        {
            yaw=roll=0;
            pitch=degrees;
            orientation=Quaternion.AngleAxis(pitch,Vector3.right);
            Apply();
        }

        public void RotateBy(float yawIncrement,float rollIncrement)
        {
            yaw=Mathf.Repeat(yaw+yawIncrement+180f,360f)-180f;
            roll=Mathf.Repeat(roll+rollIncrement+180f,360f)-180f;
            var step=Quaternion.AngleAxis(yawIncrement,Vector3.up)*Quaternion.AngleAxis(rollIncrement,Vector3.forward);
            orientation=(orientation*step).normalized;
            Apply();
        }

        void Update()
        {
            var keys=Keyboard.current;
            if(keys==null) return;
            bool zero = keys.digit1Key.isPressed || keys.numpad1Key.isPressed;
            bool ninety = keys.digit2Key.isPressed || keys.numpad2Key.isPressed;
            if (zero && !resetZeroWasHeld) ResetToPitch(0);
            if (ninety && !resetNinetyWasHeld) ResetToPitch(90);
            resetZeroWasHeld = zero; resetNinetyWasHeld = ninety;
            int y=(keys.eKey.isPressed?1:0)-(keys.qKey.isPressed?1:0);
            int r=(keys.cKey.isPressed?1:0)-(keys.zKey.isPressed?1:0);
            if(y!=0 || r!=0) RotateBy(y*degreesPerSecond*Time.deltaTime,r*degreesPerSecond*Time.deltaTime);
        }

        void Apply()
        {
            yawPivot.localRotation=Quaternion.AngleAxis(yaw,Vector3.up);
            pitchPivot.localRotation=Quaternion.AngleAxis(pitch,Vector3.right);
            rollPivot.localRotation=Quaternion.AngleAxis(roll,Vector3.forward);
            quaternionArrow.localRotation=orientation;
            SetRay(leftYaw,rollPivot.position,Vector3.up,Red);
            SetRay(leftRoll,rollPivot.position,rollPivot.forward,Blue);
            SetRay(rightYaw,quaternionArrow.position,quaternionArrow.up,Red);
            SetRay(rightRoll,quaternionArrow.position,quaternionArrow.forward,Blue);
        }

        void SetRay(LineRenderer line,Vector3 position,Vector3 direction,Color color)
        {
            if(!line) return;
            line.startColor=line.endColor=color;
            line.positionCount=2;
            line.SetPosition(0,position);
            line.SetPosition(1,position+direction*axisLength);
        }

        void OnDrawGizmos()
        {
            if(!rollPivot || !quaternionArrow) return;
            Gizmos.color=Red;
            Gizmos.DrawRay(rollPivot.position,Vector3.up*axisLength);
            Gizmos.DrawRay(quaternionArrow.position,quaternionArrow.up*axisLength);
            Gizmos.color=Blue;
            Gizmos.DrawRay(rollPivot.position,rollPivot.forward*axisLength);
            Gizmos.DrawRay(quaternionArrow.position,quaternionArrow.forward*axisLength);
        }

        static GUIStyle Text(int size,Color color,FontStyle style=FontStyle.Normal,TextAnchor anchor=TextAnchor.MiddleLeft)
        {
            var s=new GUIStyle(GUI.skin.label){fontSize=size,fontStyle=style,alignment=anchor};
            s.normal.textColor=color;
            return s;
        }

        void OnGUI()
        {
            if(!Application.isPlaying || !rollPivot || !quaternionArrow) return;
            var prior=GUI.matrix;
            const float logicalWidth=960;
            float scale=Mathf.Max(.3f,Mathf.Min(Screen.width/logicalWidth,Screen.height/460f));
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-logicalWidth*scale)*.5f,0,0),Quaternion.identity,Vector3.one*scale);
            float h=Screen.height/scale;
            GUI.Box(new Rect(14,14,932,90),GUIContent.none);
            GUI.Label(new Rect(30,20,600,28),"03  /  ВРАЩЕНИЯ В UNITY",Text(20,Color.white,FontStyle.Bold));
            GUI.Label(new Rect(30,50,550,20),"Q / E   —   Yaw        Z / C   —   Roll",Text(14,Color.white));
            GUI.Label(new Rect(30,73,170,18),"●  Красная: Yaw",Text(13,Red));
            GUI.Label(new Rect(194,73,170,18),"●  Синяя: Roll",Text(13,Blue));
            if(GUI.Button(new Rect(583,41,151,35),"1  /  Pitch 0°")) ResetToPitch(0);
            if(GUI.Button(new Rect(744,41,174,35),"2  /  Pitch 90°")) ResetToPitch(90);
            bool locked=Mathf.Abs(LeftAxisDot)>.999f;
            float y=h-87;
            GUI.Box(new Rect(14,y,452,70),GUIContent.none);
            GUI.Box(new Rect(494,y,452,70),GUIContent.none);
            GUI.Label(new Rect(28,y+4,430,23),"ЭЙЛЕР   /   YAW → PITCH → ROLL",Text(15,Color.white,FontStyle.Bold));
            GUI.Label(new Rect(28,y+27,428,19),locked?"Гимбал-лок: оси лежат на одной линии":"Yaw и Roll управляют разными осями",Text(13,locked?Red:Mint));
            GUI.Label(new Rect(28,y+46,425,18),$"Pitch {pitch:F0}°   ·   dot(Yaw, Roll) = {LeftAxisDot:F2}",Text(12,Color.white));
            GUI.Label(new Rect(508,y+4,430,23),"КВАТЕРНИОН   /   ЛОКАЛЬНЫЕ ШАГИ",Text(15,Color.white,FontStyle.Bold));
            GUI.Label(new Rect(508,y+27,430,19),"Локальные оси остаются независимыми",Text(13,Mint));
            GUI.Label(new Rect(508,y+46,430,18),$"dot(Yaw, Roll) = {RightAxisDot:F2}   ·   |q| = {Mathf.Sqrt(Quaternion.Dot(orientation,orientation)):F2}",Text(12,Color.white));
            GUI.matrix=prior;
        }
    }
}
