using UnityEngine;

namespace PawnStories
{
    [AddComponentMenu("Pawn Stories/Modules/City")]
    [DisallowMultipleComponent]
    public sealed class CityModule : SceneModule
    {
        [SerializeField] CityDesign city;
        void Reset() => city = CityDesign.Example();
        public CityDesign Settings => city?.axes == null || city.axes.Length == 0 ? city = CityDesign.Example() : city;
        public override void Install(SceneServices services) => services.Add(new CitySimulation(Settings));
    }
}
