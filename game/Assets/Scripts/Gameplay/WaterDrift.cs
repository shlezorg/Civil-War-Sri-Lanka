using UnityEngine;

namespace EchoesNorth.Gameplay
{
    /// <summary>Moves the ripples slowly across the shallow water.</summary>
    public sealed class WaterDrift : MonoBehaviour
    {
        private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");
        private Material _water = null!;

        private void Awake() => _water = GetComponent<Renderer>().material;
        private void Update() => _water.SetTextureOffset(BaseMap, new Vector2(Time.time * 0.012f, Time.time * 0.007f));
        private void OnDestroy() => Destroy(_water);
    }
}
