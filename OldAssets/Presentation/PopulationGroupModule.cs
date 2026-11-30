using System;
using UnityEngine;

namespace PawnStories
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Pawn Stories/Modules/Population Group")]
    public sealed class PopulationGroupModule : SceneModule
    {
        [SerializeField] ShiftProfile profile;
        [SerializeField, Min(1)] int unitsPerWorker = 1;

        void Reset() => UseDefaultProfile();
        internal void UseDefaultProfile() => profile = Resources.Load<ShiftProfile>("ShiftProfile");

        public override void Install(SceneServices services)
        {
            if (!profile) throw new InvalidOperationException("Выберите профиль распределения в Population Group.");
            var group = new GroupProfile(profile.workers);
            group.Define(ShiftProfile.HandlingSkill(), profile.BuildDistribution());
            var generator = new StatisticalParameterGenerator();
            services.Add(group);
            services.Add(profile);
            services.Add<IParameterGeneratorMod>(generator);
            services.Add(new BackgroundWorkCapacity(group, generator, profile.qualification, unitsPerWorker));
        }
    }
}
