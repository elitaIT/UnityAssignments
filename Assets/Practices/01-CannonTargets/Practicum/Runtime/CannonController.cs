using UnityEngine;

public sealed class CannonController : MonoBehaviour
{
    [SerializeField] Transform muzzle;
    [SerializeField] QuadraticDrag projectile;
    [SerializeField] TrajectoryRenderer trajectory;
    [SerializeField] TargetSpawner targets;
    [SerializeField] bool randomize;
    [SerializeField] float nextMass = 1.2f;
    [SerializeField] float nextRadius = 0.28f;
    [SerializeField] float speed = 12f;
    [SerializeField] Vector3 arcadeWind = new Vector3(.8f,0f,.3f);
    int shotCount;
    Transform pitch;
    Vector3 socketOffset;
    Quaternion socketRotation;
    float elevation;

    public void Setup(Transform exit, QuadraticDrag sphere, TrajectoryRenderer guide, TargetSpawner spawner)
    {
        muzzle = exit; projectile = sphere; trajectory = guide;
        targets = spawner; randomize = spawner != null;
    }

    void Start()
    {
        SelectNext();
        trajectory.Wind = randomize ? arcadeWind : Vector3.zero;
        if (!randomize) return;
        pitch = transform.Find("Pitch");
        if (!pitch) return;
        var inverse = Quaternion.Inverse(pitch.localRotation);
        socketOffset = inverse * (muzzle.localPosition - pitch.localPosition);
        socketRotation = inverse * muzzle.localRotation;
        elevation = -Mathf.DeltaAngle(0f, pitch.localEulerAngles.x);
    }

    void SelectNext()
    {
        if (!randomize) return;
        nextMass = Random.Range(0.6f, 2f);
        nextRadius = Random.Range(0.18f, 0.48f);
    }

    void Update()
    {
        float x = (Input.GetKey(KeyCode.D) ? 1 : 0) - (Input.GetKey(KeyCode.A) ? 1 : 0);
        float z = (Input.GetKey(KeyCode.W) ? 1 : 0) - (Input.GetKey(KeyCode.S) ? 1 : 0);
        float yaw = (Input.GetKey(KeyCode.E) ? 1 : 0) - (Input.GetKey(KeyCode.Q) ? 1 : 0);
        transform.Rotate(0f, yaw * 72f * Time.deltaTime, 0f);
        var p = transform.position + Vector3.ClampMagnitude(new Vector3(x, 0, z), 1f) * (4f * Time.deltaTime);
        transform.position = new Vector3(Mathf.Clamp(p.x, -9f, 9f), p.y, Mathf.Clamp(p.z, -7f, 3f));
        ReadFlightControls();
        if (Input.GetKeyDown(KeyCode.Space)) Fire();
    }

    void ReadFlightControls()
    {
        if (!randomize || !pitch) return;
        int direction = Held(KeyCode.UpArrow, KeyCode.DownArrow);
        bool more = Input.GetKey(KeyCode.Equals) || Input.GetKey(KeyCode.Plus) || Input.GetKey(KeyCode.KeypadPlus);
        bool less = Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus);
        int throttle = (more ? 1 : 0) - (less ? 1 : 0);
        SetFlightControls(elevation + direction * 38f * Time.deltaTime, speed + throttle * 9f * Time.deltaTime);
    }

    static int Held(KeyCode positive, KeyCode negative) =>
       (Input.GetKey(positive) ? 1 : 0) - (Input.GetKey(negative) ? 1 : 0);

    public void SetFlightControls(float angle, float flightSpeed)
    {
        if (!randomize || !pitch) return;
        elevation = Mathf.Clamp(angle, 2f, 53f);
        speed = Mathf.Clamp(flightSpeed, 7f, 20f);
        var tilt = Quaternion.Euler(-elevation, 0, 0);
        pitch.localRotation = tilt;
        muzzle.localPosition = pitch.localPosition + tilt * socketOffset;
        muzzle.localRotation = tilt * socketRotation;
    }


    public QuadraticDrag Fire()
    {
        var sphere = Instantiate(projectile, muzzle.position, muzzle.rotation);
        sphere.SetPhysicalParams(nextMass, nextRadius);
        sphere.Launch(muzzle.forward * speed, trajectory.Wind, trajectory.AirResistance);
        shotCount++;
        GetComponent<ArcadeShotFx>()?.Play();
        SelectNext();
        return sphere;
    }

    public void SetLessonAirResistance(bool enabled)
    {
        if (!randomize) trajectory.AirResistance = enabled;
    }

    public Vector3 PredictNextShot() => trajectory.Draw(muzzle.position, muzzle.forward * speed, nextMass, nextRadius);
    void LateUpdate() => PredictNextShot();

    void OnGUI()
    {
        var area = new Rect(18, 18, 310, randomize ? 146 : 210);
        GUI.Box(area, GUIContent.none);
        GUILayout.BeginArea(new Rect(30, 23, 286, area.height - 6));
        GUILayout.Label(randomize ? "01  /  ПУШКА И МИШЕНИ" : "02  /  БАЛЛИСТИКА");
        GUILayout.Label("WASD: перемещение   Q/E: поворот   Space: пуск");
        GUILayout.Label($"Следующий шар: масса {nextMass:F2}   радиус {nextRadius:F2}");
        if (randomize)
        {
            GUILayout.Label($"↑/↓: наклон {elevation:F0}°   +/−: скорость {speed:F1}");
            GUILayout.Label($"Выстрелы: {shotCount}   Попадания: {targets.Score}   Ветер: {arcadeWind.magnitude:F1}");
        }
        else
        {
            GUILayout.Label($"Масса: {nextMass:F2} кг");
            nextMass = GUILayout.HorizontalSlider(nextMass, 0.6f, 2f);
            GUILayout.Label($"Радиус: {nextRadius:F2} м");
            nextRadius = GUILayout.HorizontalSlider(nextRadius, 0.18f, 0.48f);
            SetLessonAirResistance(GUILayout.Toggle(trajectory.AirResistance, "Сопротивление воздуха (выкл. — вакуум)"));
        }
        GUILayout.EndArea();
    }
}




