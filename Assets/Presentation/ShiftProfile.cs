using System;
using UnityEngine;

namespace PawnStories
{
    [CreateAssetMenu(menuName = "Pawn Stories/Shift Profile")]
    public sealed class ShiftProfile : ScriptableObject
    {
        internal static ParameterDefinition HandlingSkill() =>
            new ParameterDefinition("handling", 0, 12, false, kind: ParameterKind.Skill);

        [Min(1)] public int workers = 8;
        public int seed = 4271;
        [Min(1)] public int orderSize = 48;
        [Range(0, 12)] public float qualification = 4;
        [Tooltip("X — доля популяции от 0 до 1. Y — навык от 0 до 12.")]
        public AnimationCurve skill = AnimationCurve.Linear(0, 0, 1, 12);

        public ParameterDistribution BuildDistribution()
        {
            if (workers < 1 || orderSize < 1 || skill == null || skill.length < 2)
                throw new ArgumentException("Проверьте численность, объём заказа и кривую навыка.");
            var values = new float[257];
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = skill.Evaluate(i / (float)(values.Length - 1));
                if (values[i] < 0 || values[i] > 12)
                    throw new ArgumentException("Навык должен лежать в диапазоне 0–12.");
            }
            return new ParameterDistribution(values);
        }
    }
}
