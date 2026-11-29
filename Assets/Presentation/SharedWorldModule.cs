using UnityEngine;

namespace PawnStories
{
    [DisallowMultipleComponent]
    [AddComponentMenu("Pawn Stories/Modules/Shared World")]
    public sealed class SharedWorldModule : SceneModule
    {
        [SerializeField] bool assignByPriority = false;

        public override void Install(SceneServices services)
        {
            var world = new SharedScene();
            if (assignByPriority)
                world.Dispatch.Assignment.Install("priority", new HighestPriorityAssignment());
            services.Add(world);
        }
    }
}
