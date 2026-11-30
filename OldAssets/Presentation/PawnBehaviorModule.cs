using UnityEngine;

namespace PawnStories
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Pawn Stories/Modules/Pawn Behavior")]
    public sealed class PawnBehaviorModule : SceneModule
    {
        [SerializeField] int standaloneSeed = 4271;
        [SerializeField, Range(0, 12)] float standaloneSkill = 6;
        [SerializeField, Min(1)] int standaloneOrderSize = 48;

        public override void Install(SceneServices services) =>
            services.Add(new WeightedJobPolicy());

        public override void Connect(SceneServices services)
        {
            var profile = services.Get<ShiftProfile>();
            var group = services.Get<GroupProfile>();
            var generator = services.Get<IParameterGeneratorMod>() ?? new StatisticalParameterGenerator();
            int seed = profile ? profile.seed : standaloneSeed;
            var parameters = new ActorParameters(seed, 2, group, generator);
            if (group == null) parameters.SetKnown(ShiftProfile.HandlingSkill(), standaloneSkill);
            var worker = new SimulationActor(2, parameters, services.Get<WeightedJobPolicy>(), new SkillBasedExecution());
            var shop = new SimulationActor(1, new ActorParameters(seed, 1, null, generator), null,
                services.Get<BackgroundWorkCapacity>());
            var world = services.Get<SharedScene>();
            world?.Add(shop);
            world?.Add(worker);
            services.Add(new ShiftActors(shop, worker, profile ? profile.orderSize : standaloneOrderSize));
        }
    }

    public sealed class ShiftActors
    {
        public SimulationActor Shop { get; }
        public SimulationActor Worker { get; }
        public int OrderSize { get; }

        public ShiftActors(SimulationActor shop, SimulationActor worker, int orderSize)
        {
            Shop = shop;
            Worker = worker;
            OrderSize = orderSize;
        }
    }
}
