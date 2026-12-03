using UnityEngine;
using System.Collections;

namespace UIHealthAlchemy
{
    public class PowerBarMaterial : MaterialHealhBar
    {

        public bool isRound = false;

        public float[] valuesLines;

        public GameObject[] gos;

        public override float Value
        {
            get
            {
                return _Value;
            }

            set
            {
                if (_Value == value)
                    return;

                base.Value = value;
                if (mat != null)
                    mat.SetFloat("_Value", Mathf.Clamp01(_Value) * (Max - Min) + Min);

                if (gos == null || valuesLines == null || valuesLines.Length == 0)
                    return;

                int step = Mathf.Clamp(Mathf.RoundToInt(_Value * (valuesLines.Length - 1)), 0, valuesLines.Length - 1);
                int lights = Mathf.Min(gos.Length, valuesLines.Length - 1);
                for (int i = 0; i < lights; i++)
                {
                    if (gos[i] != null)
                        gos[i].SetActive(i < step);
                }
            }
        }
    }
}
