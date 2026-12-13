using UnityEngine;

namespace SimulationCourse
{
    public sealed class GateCourse : MonoBehaviour
    {
        private static readonly Color Pending = new Color(0.42f, 0.49f, 0.56f);
        private static readonly Color Next = new Color(1f, 0.76f, 0.12f);
        private static readonly Color Done = new Color(0.15f, 0.83f, 0.53f);
        [SerializeField] private Rigidbody vehicle;
        [SerializeField] private Gate[] gates;
        private float startedAt;
        private float finishTime;
        public int Passed { get; private set; }
        public int Total => gates.Length;
        public bool Finished => Passed == Total;
        public float Elapsed => Finished ? finishTime : Passed > 0 ? Time.time - startedAt : 0f;

        private void Awake()
        {
            for (int i = 0; i < gates.Length; i++) gates[i].Bind(this, i);
            RefreshColors();
        }

        public bool IsVehicle(Rigidbody other) => other == vehicle;

        public void OnCleanPass(Gate gate)
        {
            if (Finished || gate.Index != Passed || gates[Passed] != gate) return;
            if (Passed == 0) startedAt = Time.time;
            Passed++;
            if (Finished) finishTime = Time.time - startedAt;
            RefreshColors();
        }

        public void ResetCourse()
        {
            Passed = 0;
            startedAt = finishTime = 0;
            foreach (var gate in gates) gate.ResetAttempt();
            RefreshColors();
        }

        private void RefreshColors()
        {
            for (int i = 0; i < gates.Length; i++)
                gates[i].SetColor(i < Passed ? Done : i == Passed ? Next : Pending);
        }
    }
}
